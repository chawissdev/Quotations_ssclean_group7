import { Inject, Injectable } from '@angular/core';
import { HttpEvent, HttpInterceptor, HttpHandler, HttpRequest, HttpErrorResponse } from '@angular/common/http';
import { forkJoin, Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { LoadingService } from '@app/pages/loading/loading.service';
import { NotifyService } from '../services/notify.service';
import { Router } from '@angular/router';

export type HandledError = {
  status: number;
  message: string;
  code?: string;
  parameters?: string[];
  translatedMessage?: string;
}
export interface ErrorModel {
  code: string,
  parameters: string[],
  translatedMessage?: string
}
@Injectable({
  providedIn: 'root'
})
export class ErrorHandlerInterceptor implements HttpInterceptor {
  private readonly confirmMessageCodes = new Set(['message.QORT05032', 'message.QORT06001', 'message.QORT06002', 'message.QORT10010']);


  constructor(private loading: LoadingService, @Inject('BASE_URL') private baseUrl: string, private ns: NotifyService, private router: Router) { }

  intercept(request: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
    const reg = new RegExp(this.baseUrl);

    if (reg.test(request.url)) return next.handle(request).pipe(catchError(error => this.handleError(error)));
    else return next.handle(request);
  }

  private handleError(errorResponse: HttpErrorResponse): Observable<HttpEvent<any>> {
    this.loading.forceHide();

    if (errorResponse.status === 0) this.ns.error(errorResponse.message)
    else this.handleBackendError(errorResponse);

    const parsedError = this.parseErrorBody(errorResponse.error);
    const firstError = Array.isArray(parsedError?.errors) ? parsedError.errors[0] : undefined;
    const code = typeof parsedError?.code === 'string' ? parsedError.code : firstError?.code;
    const parameters = parsedError?.parameters ?? firstError?.parameters;
    const translatedMessage = parsedError?.translatedMessage ?? firstError?.translatedMessage;
    const errer: HandledError = { status: errorResponse.status, message: errorResponse.message, code, parameters, translatedMessage }

    return throwError(() => errer);
  }

  private handleBackendError(errorResponse: HttpErrorResponse) {
    switch (errorResponse.status) {
      case 504: this.ns.error("message.STD00005")
        break;
      case 403: this.router.navigate(["/access-denied"], { replaceUrl: true });
        break;
      case 401: this.router.navigate(["/"], { replaceUrl: true });
        break;
      case 500: {
        const parsedError = this.parseErrorBody(errorResponse.error);
        if (this.isConfirmError(parsedError)) break;
        this.ns.error(parsedError?.code ?? errorResponse.error)
        break;
      }
      case 400:
      case 404:
        const backendError = this.parseErrorBody(errorResponse.error);
        if (this.isConfirmError(backendError)) break;
        if (!backendError.code && errorResponse.status == 404) {
          this.ns.error("message.STD00006", [errorResponse.url])
        }
        else if (backendError.errors) {
          if (!Array.isArray(backendError.errors)) {
            // ASP.NET Core model validation format: { "FieldName": ["error msg"] }
            const messages = Object.values(backendError.errors as Record<string, string[]>)
              .flat().join('<br>');
            this.ns.error(messages);
          }
          else if (backendError.single) {
            forkJoin((backendError.errors as ErrorModel[]).map((item: ErrorModel) => this.ns.translatedMessage(item.translatedMessage ?? item.code, item.parameters))).subscribe((translates: string[]) => {
              this.ns.error(translates.join("<br>"));
            })
          }
          else (backendError.errors as ErrorModel[]).forEach((item: ErrorModel | string) => {
            if (typeof item === 'object') this.ns.error(item.translatedMessage ?? item.code, item.parameters)
            else {
              let errorMessage = item as string;
              this.ns.error(errorMessage)
            }
          });
        }
        else if (backendError.code) {
          this.ns.error(backendError.translatedMessage ?? backendError.code, backendError.parameters)
        }
        else if ((backendError as string).includes('code')) {
          const message = JSON.parse(backendError);
          this.ns.error(message.translatedMessage ?? message.code, message.parameters)
        }
        else this.ns.error(backendError)
        break;
    }
  }

  private isConfirmError(error: any): boolean {
    if (!error) return false;
    if (this.isConfirmMessage(error.code) || this.isConfirmMessage(error.translatedMessage) || this.isConfirmCode(error.code)) return true;
    if (Array.isArray(error.errors)) {
      return error.errors.some((item: any) => {
        if (typeof item === 'string') return this.isConfirmMessage(item);
        return this.isConfirmMessage(item?.code) || this.isConfirmMessage(item?.translatedMessage) || this.isConfirmCode(item?.code);
      });
    }
    if (typeof error === 'string') return this.isConfirmMessage(error);
    return false;
  }

  private isConfirmMessage(message?: string | null): boolean {
    return typeof message === 'string' && message.startsWith('CONFIRM:');
  }
  private isConfirmCode(code?: string | null): boolean {
    return typeof code === 'string' && this.confirmMessageCodes.has(code);
  }

  private parseErrorBody(error: any): any {
    if (typeof error === 'string') {
      try { return JSON.parse(error); } catch { return error; }
    }
    return error;
  }

}
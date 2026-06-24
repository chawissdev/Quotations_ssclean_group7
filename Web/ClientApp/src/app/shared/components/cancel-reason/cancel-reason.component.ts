import { Component } from '@angular/core';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';

// Modal เดียวที่รวมทั้งคำยืนยันและฟอร์มกรอกเหตุผลการยกเลิกไว้ในที่เดียว
// แทน window.prompt เดิม (เด้ง native alert ของ browser แยกจาก modal ยืนยัน ทำให้ดูเหมือนกรอกซ้ำสองที่)
// data.message: ข้อความยืนยัน เช่น "ต้องการยกเลิกแฟ้มราคานี้หรือไม่?"
// ref.close(note: string) เมื่อกดยืนยัน, ref.close(undefined) เมื่อกดยกเลิก/ปิด modal
@Component({
  selector: 'x-cancel-reason',
  template: `
    <p>{{ cf.data?.message }}</p>
    <div class="field">
      <label for="cancelNote">เหตุผลการยกเลิก <span class="text-red-500">*</span></label>
      <textarea
        id="cancelNote"
        pInputTextarea
        class="w-full"
        rows="3"
        [value]="note"
        (input)="note = $any($event.target).value"
        placeholder="กรุณาระบุเหตุผลการยกเลิก"
        autofocus
      ></textarea>
      <small class="p-error" *ngIf="touched && !note.trim()">กรุณาระบุเหตุผล</small>
    </div>
    <br>
    <div class="flex flex-wrap justify-content-end gap-2">
      <button label="ยกเลิก" class="p-button-outlined" (click)="close()"></button>
      <button label="ยืนยัน" (click)="confirm()"></button>
    </div>`
})
export class CancelReasonComponent {
  note: string = '';
  touched: boolean = false;

  constructor(public cf: DynamicDialogConfig, private ref: DynamicDialogRef) { }

  confirm() {
    this.touched = true;
    if (!this.note.trim()) return;
    this.ref.close(this.note.trim());
  }

  close() {
    this.ref.close(undefined);
  }
}

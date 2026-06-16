import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { QoQodt01DetailDTO } from '@app/models/qo/qo-qodt01.model';
import { Qodt01Service } from './qodt01.service';

@Component({
  selector: 'x-qodt01-detail',
  templateUrl: './qodt01-detail.component.html'
})
export class Qodt01DetailComponent implements OnInit {
  arMasterId = '';
  detail?: QoQodt01DetailDTO;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private sv: Qodt01Service
  ) {}

  ngOnInit(): void {
    this.arMasterId = this.route.snapshot.paramMap.get('id') ?? '';
    if (this.arMasterId) {
      this.sv.detail(this.arMasterId).subscribe(detail => this.detail = detail);
    }
  }

  back(): void {
    this.router.navigate(['qo/qodt01']);
  }
}

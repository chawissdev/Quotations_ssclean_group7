import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { QoQodt01ListDTO, Qodt01ListQuery } from '@app/models/qo/qo-qodt01.model';
import { Qodt01Service } from './qodt01.service';

@Component({
  selector: 'x-qodt01',
  templateUrl: './qodt01.component.html'
})
export class Qodt01Component implements OnInit {
  list: QoQodt01ListDTO[] = [];
  filter: Qodt01ListQuery = {};

  constructor(
    private sv: Qodt01Service,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.search();
  }

  search(): void {
    this.sv.list(this.filter).subscribe(list => this.list = list);
  }

  clearFilter(): void {
    this.filter = {};
    this.search();
  }

  openDetail(row: QoQodt01ListDTO): void {
    this.router.navigate(['qo/qodt01/detail', row.arMasterId]);
  }
}

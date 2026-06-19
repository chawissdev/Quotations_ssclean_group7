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
  // autocomplete/dropdown helpers
  allList: QoQodt01ListDTO[] = [];
  allArCodes: string[] = [];
  allSalesIds: string[] = [];
  salesSuggestions: string[] = [];
  arCodeSuggestions: string[] = [];
  soSubtypeSuggestions: any[] = [];
  statusFromSuggestions: any[] = [];
  statusToSuggestions: any[] = [];
  paymentSuggestions: any[] = [];
  statusOptions = [
    { label: 'All', value: '' },
    { label: 'New', value: 'N' },
    { label: 'Submitted', value: 'S' },
    { label: 'Waiting', value: 'W' },
    { label: 'Approved', value: 'A' },
    { label: 'Revision', value: 'R' }
  ];

  constructor(
    private sv: Qodt01Service,
    private router: Router
  ) {}

  ngOnInit(): void {
    // fetch master data and initial list
    this.sv.master().subscribe(m => {
      this.statusOptions = [
        { label: 'All', value: '' },
        { label: 'New', value: 'N' },
        { label: 'Submitted', value: 'S' },
        { label: 'Waiting', value: 'W' },
        { label: 'Approved', value: 'A' },
        { label: 'Revision', value: 'R' }
      ];

      this.soSubtypeOptions = (m.ddlSoSubtype ?? []).map(x => ({ label: x.text ?? x.value, value: x.value ? Number(x.value) : null }));
      this.paymentOptions = (m.ddlPaymentCode ?? []).map(x => ({ label: x.text ?? x.value, value: x.value }));
      this.allArCodes = (m.ddlArCode ?? []).map(x => x.value?.toString() ?? '');
      this.allSalesIds = (m.ddlSalesId ?? []).map(x => x.value?.toString() ?? '');
      this.arCodeSuggestions = [...this.allArCodes];
      this.salesSuggestions = [...this.allSalesIds];
      this.soSubtypeSuggestions = [...this.soSubtypeOptions];
      this.statusFromSuggestions = [...this.statusOptions];
      this.statusToSuggestions = [...this.statusOptions];
      this.paymentSuggestions = [...this.paymentOptions];

      this.sv.list().subscribe(list => {
        this.allList = list;
        this.list = list;
      });
    });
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

  openNewRevision(row: QoQodt01ListDTO): void {
    this.router.navigate(['qo/detail', row.arMasterId]);
  }

  searchSales(event: any) {
    const q = (event.query ?? '').toLowerCase();
    this.salesSuggestions = this.allSalesIds.filter(x => x.toLowerCase().includes(q));
  }

  searchArCode(event: any) {
    const q = (event.query ?? '').toLowerCase();
    this.arCodeSuggestions = this.allArCodes.filter(x => x.toLowerCase().includes(q));
  }

  get soSubtypeObj() {
    return this.soSubtypeOptions.find(x => x.value === this.filter.soSubtypeId) || null;
  }
  set soSubtypeObj(val: any) {
    this.filter.soSubtypeId = val ? (val.value ?? val) : undefined;
  }

  get statusFromObj() {
    return this.statusOptions.find(x => x.value === this.filter.statusFrom) || null;
  }
  set statusFromObj(val: any) {
    this.filter.statusFrom = val ? (val.value ?? val) : undefined;
  }

  get statusToObj() {
    return this.statusOptions.find(x => x.value === this.filter.statusTo) || null;
  }
  set statusToObj(val: any) {
    this.filter.statusTo = val ? (val.value ?? val) : undefined;
  }

  get paymentObj() {
    return this.paymentOptions.find(x => x.value === this.filter.paymentCode) || null;
  }
  set paymentObj(val: any) {
    this.filter.paymentCode = val ? (val.value ?? val) : undefined;
  }

  searchSoSubtype(event: any) {
    const q = (event.query ?? '').toLowerCase();
    this.soSubtypeSuggestions = this.soSubtypeOptions.filter(x =>
      (x.label ?? '').toLowerCase().includes(q)
    );
  }

  searchStatusFrom(event: any) {
    const q = (event.query ?? '').toLowerCase();
    this.statusFromSuggestions = this.statusOptions.filter(x =>
      (x.label ?? '').toLowerCase().includes(q)
    );
  }

  searchStatusTo(event: any) {
    const q = (event.query ?? '').toLowerCase();
    this.statusToSuggestions = this.statusOptions.filter(x =>
      (x.label ?? '').toLowerCase().includes(q)
    );
  }

  searchPayment(event: any) {
    const q = (event.query ?? '').toLowerCase();
    this.paymentSuggestions = this.paymentOptions.filter(x =>
      (x.label ?? '').toLowerCase().includes(q)
    );
  }

  // new dropdown option containers
  soSubtypeOptions: { label: string; value: any }[] = [];
  paymentOptions: { label: string; value: any }[] = [];
}

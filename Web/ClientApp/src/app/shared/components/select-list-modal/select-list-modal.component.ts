import { Component, OnInit } from '@angular/core';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';

// คอลัมน์ที่จะแสดงใน popup — headerKey = translate key, field = ชื่อ property บน item
export interface SelectListColumn {
  field: string;
  headerKey: string;
  width?: string;
}

// ตัวเลือก filter "ประเภท" แบบ radio เหนือช่องค้นหา (เช่น สินค้า/บริการ/ทั้งหมด) — value 'ALL' = ไม่กรอง
export interface SelectListTypeFilterOption {
  value: string;
  labelKey: string;
}

export interface SelectListTypeFilter {
  field: string;
  options: SelectListTypeFilterOption[];
}

// ข้อมูลที่ผู้เรียกต้องส่งเข้ามาผ่าน ModalService.openComponent({ data: ... })
export interface SelectListModalData {
  items: any[];
  columns: SelectListColumn[];
  searchFields: string[];
  valueField: string;
  excludeValues?: any[];
  typeFilter?: SelectListTypeFilter;
}

@Component({
  selector: 'x-select-list-modal',
  templateUrl: './select-list-modal.component.html'
})
export class SelectListModalComponent implements OnInit {
  columns: SelectListColumn[] = [];
  searchFields: string[] = [];
  valueField = 'value';
  typeFilter?: SelectListTypeFilter;
  selectedType = 'ALL';

  allItems: any[] = [];
  filteredItems: any[] = [];
  searchText = '';
  selectedValues = new Set<any>();

  constructor(public cf: DynamicDialogConfig, private ref: DynamicDialogRef) {}

  ngOnInit(): void {
    const data: SelectListModalData = this.cf.data ?? {};
    this.columns = data.columns ?? [];
    this.searchFields = data.searchFields ?? [];
    this.valueField = data.valueField ?? 'value';
    this.typeFilter = data.typeFilter;

    const excluded = new Set(data.excludeValues ?? []);
    this.allItems = (data.items ?? []).filter(i => !excluded.has(i[this.valueField]));
    this.filteredItems = this.allItems;
  }

  private applyFilters(): void {
    const q = (this.searchText ?? '').trim().toLowerCase();
    this.filteredItems = this.allItems.filter(item => {
      const matchesQuery = !q || this.searchFields.some(f => (item[f] ?? '').toString().toLowerCase().includes(q));
      const matchesType = !this.typeFilter || this.selectedType === 'ALL' || item[this.typeFilter.field] === this.selectedType;
      return matchesQuery && matchesType;
    });
  }

  search(): void {
    this.applyFilters();
  }

  onTypeFilterChange(): void {
    this.applyFilters();
  }

  clear(): void {
    this.searchText = '';
    this.applyFilters();
  }

  isSelected(item: any): boolean {
    return this.selectedValues.has(item[this.valueField]);
  }

  toggle(item: any, checked: boolean): void {
    if (checked) this.selectedValues.add(item[this.valueField]);
    else this.selectedValues.delete(item[this.valueField]);
  }

  get allFilteredSelected(): boolean {
    return this.filteredItems.length > 0 && this.filteredItems.every(i => this.isSelected(i));
  }

  toggleAllFiltered(checked: boolean): void {
    for (const item of this.filteredItems) this.toggle(item, checked);
  }

  get selectedCount(): number {
    return this.selectedValues.size;
  }

  confirm(): void {
    const selected = this.allItems.filter(i => this.isSelected(i));
    this.ref.close(selected);
  }

  close(): void {
    this.ref.close(undefined);
  }
}

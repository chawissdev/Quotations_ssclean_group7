import { Component, Input, OnChanges, SimpleChanges } from '@angular/core';
import { BaseFormField } from '../base-form';
import { SelectItem } from 'primeng/api';

@Component({
  selector: 'dropdown',
  templateUrl: './dropdown.component.html'
})
export class DropdownComponent extends BaseFormField implements OnChanges {
  @Input() items: SelectItem[] = [];
  @Input() label: string;
  @Input() filter: boolean = true;
  @Input() showClear: boolean = true;
  @Input() floatLabel: boolean = false;
  @Input() helpText: string = "";
  @Input() axis: "horizontal" | "vertical" = "vertical"
  @Input() helpTextClass: string = ''
  private modelValue: any = null;

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['items']) {
      this.value = this.findItem(this.modelValue);
    }
  }

  override writeValue(value: any): void {
    this.modelValue = value?.value ?? value;
    this.value = this.findItem(this.modelValue);
  }

  onSelected(obj: any) {
    this.modelValue = obj?.value ?? null;
    this.value = this.findItem(this.modelValue);
    this.onChange(this.modelValue)
  }

  private findItem(value: any): SelectItem | undefined {
    return this.items?.find(f => f.value == value);
  }
}

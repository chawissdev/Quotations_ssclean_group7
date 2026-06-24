import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Qodt01Service } from '../qodt01.service';
import { QoMasterDetailDTO, PreviewDiscountResult } from '@app/models/qo/qo-qodt01.model';
import { ContentUploadService } from '@app/shared/services/content-upload.service';
import { AttachmentType, Category } from '@app/shared/types/data.types';
import { MessageService } from 'primeng/api';
import { Subject } from 'rxjs';
import { debounceTime } from 'rxjs/operators';

@Component({
  selector: 'x-qo-detail',
  templateUrl: './qo-detail.component.html',
  styleUrls: ['./qo-detail.component.css'],
  providers: [MessageService]
})
export class QoDetailComponent implements OnInit {
  arMasterId = '';
  detail?: QoMasterDetailDTO;
  loading = false;

  // p-tag สถานะข้าง header (pattern เดียวกับ QORT05): map status -> severity
  get statusSeverity(): 'success' | 'warning' | 'info' | 'danger' | undefined {
    switch (this.detail?.status) {
      case 'A': return 'success';   // อนุมัติ
      case 'W': return 'warning';   // รออนุมัติ
      case 'R': return 'danger';    // ส่งกลับ
      case 'C': return 'danger';    // ยกเลิก
      case 'O': return 'info';      // อ้างอิงใบสั่งขาย
      default:  return 'info';      // N ปกติ
    }
  }

  // Save Revision Remark Dialog
  showRemarkDialog = false;
  revisionRemark = '';

  // preview ส่วนลดทันทีตอนเลือก/ลบโปรโมชั่น หรือแก้ไขจำนวน/ราคาเสนอขาย — ไม่ต้องกด "บันทึก" ก่อน
  previewResult?: PreviewDiscountResult;
  previewLoading = false;
  private previewTrigger$ = new Subject<void>();

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private sv: Qodt01Service,
    private uploadService: ContentUploadService,
    private messageService: MessageService
  ) {
    // debounce กันยิง API ถี่เกินไปตอนผู้ใช้พิมพ์แก้ราคา/จำนวนรัว ๆ
    this.previewTrigger$.pipe(debounceTime(300)).subscribe(() => this.runPreview());
  }

  ngOnInit(): void {
    this.arMasterId = this.route.snapshot.paramMap.get('id') ?? '';
    if (this.arMasterId) {
      this.loadData();
    }
    this.loadDropdownData();
  }

  loadData(): void {
    this.loading = true;
    this.sv.qoMasterDetail(this.arMasterId).subscribe({
      next: (data) => {
        this.detail = data;
        this.loading = false;
        this.triggerPreview();
      },
      error: (err) => {
        this.messageService.add({
          severity: 'error',
          summary: 'เกิดข้อผิดพลาด',
          detail: err.message || 'ไม่สามารถโหลดข้อมูลได้'
        });
        this.loading = false;
      }
    });
  }

  // เรียกทุกครั้งที่โปรโมชั่นหรือรายการสินค้าเปลี่ยน (debounce 300ms กันยิงถี่)
  triggerPreview(): void {
    this.previewTrigger$.next();
  }

  private runPreview(): void {
    if (!this.detail) return;
    const selectedProIds = this.detail.promotions.map(p => p.proId);

    this.previewLoading = true;
    this.sv.previewDiscount(this.detail.items, selectedProIds).subscribe({
      next: (res) => {
        this.previewResult = res;
        this.previewLoading = false;
      },
      error: () => {
        // preview ล้มเหลวไม่ต้องกวนผู้ใช้ด้วย error toast — แค่ใช้ค่าจาก detail.discRate/discAmt เดิมไปก่อน
        this.previewLoading = false;
      }
    });
  }

  // โหลดข้อมูล dropdown (สินค้า/บริการ + โปรโมชั่น) ไว้ล่วงหน้า — ไม่ใช้ popup แล้ว
  loadDropdownData(): void {
    this.sv.availableGoods().subscribe({
      next: (data) => this.availableGoodsList = data,
      error: (err) => {
        this.messageService.add({
          severity: 'error',
          summary: 'ดึงข้อมูลสินค้า/บริการล้มเหลว',
          detail: err.message || 'ไม่สามารถโหลดรายการสินค้า/บริการได้'
        });
      }
    });
    this.sv.availablePromotions().subscribe({
      next: (data) => {
        this.availablePromotionsList = data.map(p => ({
          ...p,
          displayName: `${p.proNo} - ${p.proDescTh}`
        }));
      },
      error: (err) => {
        this.messageService.add({
          severity: 'error',
          summary: 'ดึงข้อมูลโปรโมชั่นล้มเหลว',
          detail: err.message || 'ไม่สามารถโหลดรายการโปรโมชั่นได้'
        });
      }
    });
  }

  // ตัดสินค้า/บริการที่ถูกเพิ่มลงรายการแล้วออกจาก dropdown
  get availableGoodsToAdd(): any[] {
    const usedItemIds = new Set((this.detail?.items ?? []).map(i => i.itemId));
    return this.availableGoodsList.filter(g => !usedItemIds.has(g.itemId));
  }

  // ตัดโปรโมชั่นที่ถูกเพิ่มในรายการแล้วออกจาก dropdown (grid ไม่มี checkbox เลือก/ไม่เลือกแล้ว —
  // ทุกแถวใน detail.promotions ถือว่า "เลือกใช้" เสมอ, ลบออกจาก grid ด้วยปุ่ม "ลบ" แทน)
  get availablePromotionsToAdd(): any[] {
    const usedProIds = new Set((this.detail?.promotions ?? []).map(p => p.proId));
    return this.availablePromotionsList.filter(p => !usedProIds.has(p.proId));
  }

  onPriceChange(item: any): void {
    // Automatically set revision flag if offer price is different from price list price
    if (item.uPriceEx !== item.uPriceList) {
      item.revisionFlag = true;
    }
    this.triggerPreview();
  }

  // รวมทั้งสิ้น (แสดงผลเท่านั้น คำนวณจริงฝั่ง backend ตอนบันทึก)
  get itemsTotalAmt(): number {
    return (this.detail?.items ?? []).reduce((sum, item) => sum + (item.uPriceEx * item.qty), 0);
  }

  // ส่วนลด % / ส่วนลดจำนวนเงิน เป็นค่าที่คำนวณจาก backend ตามโปรโมชั่นที่เลือกเสมอ
  // (ดู SaveQoRevision.cs) — แสดงผลอย่างเดียว ไม่ให้ผู้ใช้พิมพ์แก้เอง

  // คอลัมน์ "อัตราบรรจุ/หน่วย": ใช้ ratioSetupName ก่อน, ถ้าไม่มี fallback เป็น unitCode/unitName,
  // ถ้าไม่มีทั้งคู่ (เช่นบริการที่ไม่มีหน่วยนับ) แสดง "-"
  unitDisplay(item: any): string {
    if (item.ratioSetupName) return item.ratioSetupName;
    if (item.unitCode) return item.unitCode + (item.unitName ? ' - ' + item.unitName : '');
    return '-';
  }

  deleteItem(index: number): void {
    this.detail?.items.splice(index, 1);
    this.messageService.add({
      severity: 'info',
      summary: 'ลบรายการ',
      detail: 'ลบสินค้า/บริการออกจากรายการแล้ว'
    });
    this.triggerPreview();
  }

  // ปุ่ม "+" ข้างคำอธิบายเพิ่มเติม: บันทึก item_desc ปัจจุบันเป็นค่าเริ่มต้นของรายการนี้ใน master (qo_detail_desc)
  addItemDescToMaster(item: any): void {
    if (!item.itemDesc || !item.itemDesc.trim()) {
      this.messageService.add({
        severity: 'warn',
        summary: 'คำเตือน',
        detail: 'กรุณาระบุคำอธิบายก่อนเพิ่มเป็นค่าเริ่มต้น'
      });
      return;
    }
    this.sv.addItemDesc(item.itemId, item.itemDesc).subscribe({
      next: () => {
        this.messageService.add({
          severity: 'success',
          summary: 'บันทึกคำอธิบายสำเร็จ',
          detail: 'ตั้งเป็นค่าเริ่มต้นสำหรับสินค้า/บริการนี้แล้ว'
        });
      },
      error: (err) => {
        this.messageService.add({
          severity: 'error',
          summary: 'บันทึกคำอธิบายล้มเหลว',
          detail: err.message || 'เกิดข้อผิดพลาด'
        });
      }
    });
  }

  onUpload(event: any): void {
    const file = event.target.files[0];
    if (!file) return;

    this.loading = true;
    this.uploadService.upload(file, AttachmentType.File, Category.Defalt).subscribe({
      next: (res: any) => {
        if (res && res.id) {
          const maxSeq = this.detail?.contents.reduce((max, item) => item.seq > max ? item.seq : max, 0) ?? 0;
          this.detail?.contents.push({
            seq: maxSeq + 1,
            contentId: res.id,
            contentDesc: '',
            fileName: res.name,
            filePath: res.path,
            revisionFlag: true // Default uploaded file to true revision flag
          });
          this.messageService.add({
            severity: 'success',
            summary: 'แนบเอกสารสำเร็จ',
            detail: file.name
          });
        }
        this.loading = false;
      },
      error: (err) => {
        this.messageService.add({
          severity: 'error',
          summary: 'แนบเอกสารล้มเหลว',
          detail: err.message || 'เกิดข้อผิดพลาดในการอัปโหลด'
        });
        this.loading = false;
      }
    });
    // Clear input
    event.target.value = '';
  }

  deleteContent(index: number): void {
    this.detail?.contents.splice(index, 1);
    this.messageService.add({
      severity: 'info',
      summary: 'ลบเอกสารแนบ',
      detail: 'ลบเอกสารออกจากรายการแล้ว'
    });
  }

  validateForm(): boolean {
    if (!this.detail) return false;

    // Check if at least one item has quantity
    const hasActiveItems = this.detail.items.some(x => x.qty > 0);
    if (!hasActiveItems) {
      this.messageService.add({
        severity: 'warn',
        summary: 'คำเตือน',
        detail: 'กรุณากรอกปริมาณสินค้า/บริการอย่างน้อย 1 รายการ'
      });
      return false;
    }

    const hasEndDate = !!this.detail.endDate;
    const hasLeadTime = !!this.detail.leadTime && this.detail.leadTime > 0;

    // requirement B115: ราคามีผลถึง (endDate) หรือ จำนวนวัน (leadTime)
    // ต้องกรอกอย่างใดอย่างหนึ่ง
    if (!hasEndDate && !hasLeadTime) {
      this.messageService.add({
        severity: 'warn',
        summary: 'คำเตือน',
        detail: "กรุณาระบุ 'ราคามีผลถึง' หรือ 'จำนวนวันนับจากวันที่เสนอราคา' อย่างใดอย่างหนึ่ง"
      });
      return false;
    }

    // ต้องเลือกอย่างใดอย่างหนึ่ง — กรอกทั้งคู่พร้อมกันไม่ได้
    if (hasEndDate && hasLeadTime) {
      this.messageService.add({
        severity: 'warn',
        summary: 'คำเตือน',
        detail: "กรุณาระบุ 'ราคามีผลถึง' หรือ 'จำนวนวัน' อย่างใดอย่างหนึ่งเท่านั้น (ไม่กรอกทั้งสองช่อง)"
      });
      return false;
    }

    // ราคามีผลถึง ต้องเป็นวันที่หลังวันที่เสนอราคา
    if (hasEndDate) {
      const qoDate = this.detail.qoDate ? new Date(this.detail.qoDate) : new Date();
      const endDate = new Date(this.detail.endDate!);
      // เทียบเฉพาะวันที่ (ตัดเวลา)
      qoDate.setHours(0, 0, 0, 0);
      endDate.setHours(0, 0, 0, 0);
      if (endDate <= qoDate) {
        this.messageService.add({
          severity: 'warn',
          summary: 'คำเตือน',
          detail: "'ราคามีผลถึง' ต้องเป็นวันที่หลังวันที่เสนอราคา"
        });
        return false;
      }
    }

    return true;
  }

  openSaveDialog(): void {
    if (!this.validateForm()) return;

    // requirement C67/D124: หมายเหตุการเปลี่ยน Revision แสดงเฉพาะเอกสารที่ทำ revision
    // ใบใหม่ (ยังไม่มี qoId = ยังไม่มีใบเสนอราคาของลูกค้านี้) บันทึกได้เลย ไม่ต้องกรอก remark
    // ใบที่มีอยู่แล้ว (มี qoId) การบันทึก = ทำ revision ใหม่ → เด้ง popup ให้กรอกเหตุผล
    if (this.detail?.qoId) {
      this.revisionRemark = '';
      this.showRemarkDialog = true;
    } else {
      this.revisionRemark = '';
      this.save();
    }
  }

  save(): void {
    if (!this.detail) return;

    this.detail.revisionRemark = this.revisionRemark;

    this.loading = true;
    this.sv.saveRevision(this.detail).subscribe({
      next: (res) => {
        this.messageService.add({
          severity: 'success',
          summary: 'บันทึกสำเร็จ',
          detail: 'บันทึก Revision ใหม่เรียบร้อยแล้ว'
        });
        this.showRemarkDialog = false;
        this.loading = false;
        this.router.navigate(['qo/qodt01']);
      },
      error: (err) => {
        this.messageService.add({
          severity: 'error',
          summary: 'บันทึกล้มเหลว',
          detail: err.message || 'เกิดข้อผิดพลาดในการบันทึกข้อมูล'
        });
        this.loading = false;
      }
    });
  }

  // Dropdown inline แทน popup
  availablePromotionsList: any[] = [];
  selectedPromotionToAdd: any = null;

  availableGoodsList: any[] = [];
  selectedProductToAdd: any = null;

  addPromotion(): void {
    if (!this.selectedPromotionToAdd || !this.detail) return;

    const existing = this.detail.promotions.find(p => p.proId === this.selectedPromotionToAdd.proId);
    if (!existing) {
      this.detail.promotions.push({
        proId: this.selectedPromotionToAdd.proId,
        proNo: this.selectedPromotionToAdd.proNo,
        proDescTh: this.selectedPromotionToAdd.proDescTh,
        proDescEn: this.selectedPromotionToAdd.proDescEn,
        startDate: this.selectedPromotionToAdd.startDate,
        endDate: this.selectedPromotionToAdd.endDate,
        currCode: this.selectedPromotionToAdd.currCode,
        status: this.selectedPromotionToAdd.status,
        statusName: this.selectedPromotionToAdd.statusName || 'อนุมัติ',
        proType: this.selectedPromotionToAdd.proType,
        selected: true,
        revisionFlag: true
      });
    }

    this.selectedPromotionToAdd = null;
    this.messageService.add({
      severity: 'success',
      summary: 'เพิ่มโปรโมชั่นสำเร็จ',
      detail: 'เพิ่มโปรโมชั่นในรายการแล้ว'
    });
    this.triggerPreview();
  }

  // ปุ่ม "ลบ" ในแท็บโปรโมชั่น (requirement ใช้ปุ่มลบแทนการ uncheck "เลือก")
  removePromotion(index: number): void {
    this.detail?.promotions.splice(index, 1);
    this.messageService.add({
      severity: 'info',
      summary: 'ลบโปรโมชั่น',
      detail: 'ลบโปรโมชั่นออกจากรายการแล้ว'
    });
    this.triggerPreview();
  }

  addProduct(): void {
    if (!this.selectedProductToAdd || !this.detail) return;

    const existing = this.detail.items.find(item => item.itemId === this.selectedProductToAdd.itemId);
    if (existing) {
      if (existing.qty === 0) {
        existing.qty = 1;
      } else {
        existing.qty += 1;
      }
      existing.revisionFlag = true;
      this.onPriceChange(existing);
    } else {
      this.detail.items.push({
        itemId: this.selectedProductToAdd.itemId,
        itemCode: this.selectedProductToAdd.itemCode,
        itemName: this.selectedProductToAdd.itemName,
        productType: this.selectedProductToAdd.productType,
        ratioSetupId: this.selectedProductToAdd.ratioSetupId,
        ratioSetupName: this.selectedProductToAdd.ratioSetupName,
        unitId: this.selectedProductToAdd.unitId,
        unitCode: this.selectedProductToAdd.unitCode,
        unitName: this.selectedProductToAdd.unitName,
        uPriceList: this.selectedProductToAdd.exfacPrice,
        uPriceEx: this.selectedProductToAdd.exfacPrice,
        qty: 1,
        netAmt: this.selectedProductToAdd.exfacPrice,
        itemDesc: this.selectedProductToAdd.itemName,
        revisionFlag: true,
        plId: this.selectedProductToAdd.plId
      });
    }

    this.selectedProductToAdd = null;
    this.messageService.add({
      severity: 'success',
      summary: 'เพิ่มสินค้า/บริการสำเร็จ',
      detail: 'เพิ่มสินค้า/บริการในรายการแล้ว'
    });
    this.triggerPreview();
  }

  back(): void {
    this.router.navigate(['qo/qodt01']);
  }
}

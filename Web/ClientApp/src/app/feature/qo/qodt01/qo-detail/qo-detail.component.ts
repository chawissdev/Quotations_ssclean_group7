import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Qodt01Service } from '../qodt01.service';
import { QoMasterDetailDTO, PreviewDiscountResult } from '@app/models/qo/qo-qodt01.model';
import { ContentUploadService } from '@app/shared/services/content-upload.service';
import { AttachmentType, Category } from '@app/shared/types/data.types';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import { CancelReasonComponent } from '@app/shared/components/cancel-reason/cancel-reason.component';
import { Subject } from 'rxjs';
import { debounceTime, filter, switchMap } from 'rxjs/operators';

@Component({
  selector: 'x-qo-detail',
  templateUrl: './qo-detail.component.html',
  styleUrls: ['./qo-detail.component.css']
})
export class QoDetailComponent implements OnInit {
  arMasterId = '';
  detail?: QoMasterDetailDTO;
  loading = false;

  // Print properties
  displayPrintDialog = false;
  showVat = false;
  selectedVatType = 'I';
  vatTypes = [
    { value: 'E', text: 'Exclude VAT (แยกนอก)' },
    { value: 'I', text: 'Include VAT (รวมใน)' },
    { value: 'N', text: 'No VAT (ไม่มีภาษี)' }
  ];
  printData?: any;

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

  // translate key ของสถานะ (pattern เดียวกับ priceStatusLabelKey ของ QORT05/06/07) — su.program_label field StatusN/W/A/C/R
  get statusKey(): string {
    switch (this.detail?.status) {
      case 'N': return 'label.QODT01.StatusN';
      case 'W': return 'label.QODT01.StatusW';
      case 'A': return 'label.QODT01.StatusA';
      case 'C': return 'label.QODT01.StatusC';
      case 'R': return 'label.QODT01.StatusR';
      default:  return '';
    }
  }

  // เหตุผลการทำ revision — ตอนนี้เป็น field ธรรมดาในฟอร์มหน้า detail (ไม่ใช่ popup แล้ว)
  // แสดงเฉพาะตอนเข้าหน้านี้ผ่านปุ่ม "+" (new revision) เท่านั้น — requirement D124
  revisionRemark = '';

  // โหมดของหน้านี้: 'revision' = กดปุ่ม "+" มาทำ revision ใหม่ (เฉพาะสถานะ A เท่านั้น),
  // ไม่งั้นคือการแก้ไขปกติ (in-place edit) ไม่ว่าจะอยู่สถานะไหนที่แก้ไขได้
  isRevisionMode = false;

  // ปุ่ม workflow (pattern เดียวกับ QORT05/06): แสดงเฉพาะตามสถานะปัจจุบัน
  // N/R --ยืนยัน--> W --อนุมัติ--> A
  //             W --ส่งกลับ--> R
  // N/R --ยกเลิก--> C
  // ห้ามบันทึกแก้ไขขณะรออนุมัติ/อนุมัติ/ยกเลิกแล้ว — แก้ไขได้แค่ N (บันทึก) หรือ R (ส่งกลับ) หรือเอกสารใหม่
  // โหมด revision (เข้าผ่านปุ่ม "+"): บันทึกได้เสมอ (เพราะสถานะปัจจุบันต้องเป็น A อยู่แล้ว)
  get canSave(): boolean {
    if (!this.detail?.qoId) return true; // เอกสารใหม่ (ลูกค้ายังไม่มีใบเสนอราคา)
    if (this.isRevisionMode) return this.detail?.status === 'A';
    return this.detail?.status === 'N' || this.detail?.status === 'R';
  }
  get canSubmit(): boolean {
    return !!this.detail?.qoId && !this.isRevisionMode && (this.detail?.status === 'N' || this.detail?.status === 'R');
  }
  get canApproveOrReject(): boolean {
    return !!this.detail?.qoId && !this.isRevisionMode && this.detail?.status === 'W';
  }
  get canCancel(): boolean {
    return !!this.detail?.qoId && !this.isRevisionMode && (this.detail?.status === 'N' || this.detail?.status === 'R');
  }

  // preview ส่วนลดทันทีตอนเลือก/ลบโปรโมชั่น หรือแก้ไขจำนวน/ราคาเสนอขาย — ไม่ต้องกด "บันทึก" ก่อน
  previewResult?: PreviewDiscountResult;
  previewLoading = false;
  private previewTrigger$ = new Subject<void>();

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private sv: Qodt01Service,
    private uploadService: ContentUploadService,
    private md: ModalService,
    private ms: NotifyService
  ) {
    // debounce กันยิง API ถี่เกินไปตอนผู้ใช้พิมพ์แก้ราคา/จำนวนรัว ๆ
    this.previewTrigger$.pipe(debounceTime(300)).subscribe(() => this.runPreview());
  }

  ngOnInit(): void {
    this.arMasterId = this.route.snapshot.paramMap.get('id') ?? '';
    this.isRevisionMode = this.route.snapshot.queryParamMap.get('mode') === 'revision';
    if (this.arMasterId) {
      this.loadData();
    }
    this.loadDropdownData();
  }

  // p-calendar ต้องการ Date object — แปลงจาก ISO string ที่ backend ส่งมา
  // (pattern เดียวกับ qort05-detail.component.ts) ไม่งั้น qoDate/endDate จะแสดงเป็นช่องว่างเปล่า
  private coerceDates(): void {
    if (!this.detail) return;
    if (this.detail.qoDate) this.detail.qoDate = new Date(this.detail.qoDate) as any;
    if (this.detail.endDate) this.detail.endDate = new Date(this.detail.endDate) as any;
  }

  loadData(): void {
    this.loading = true;
    this.sv.qoMasterDetail(this.arMasterId).subscribe({
      next: (data) => {
        this.detail = data;
        this.coerceDates();
        this.loading = false;
        this.triggerPreview();
      },
      error: (err) => {
        this.ms.error(err.message || 'ไม่สามารถโหลดข้อมูลได้');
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
    this.sv.previewDiscount(this.detail.items, selectedProIds, this.detail.arCode).subscribe({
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
      error: (err) => this.ms.error(err.message || 'ไม่สามารถโหลดรายการสินค้า/บริการได้')
    });
    this.sv.availablePromotions().subscribe({
      next: (data) => {
        this.availablePromotionsList = data.map(p => ({
          ...p,
          displayName: `${p.proNo} - ${p.proDescTh}`
        }));
      },
      error: (err) => this.ms.error(err.message || 'ไม่สามารถโหลดรายการโปรโมชั่นได้')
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
    this.ms.info('ลบสินค้า/บริการออกจากรายการแล้ว');
    this.triggerPreview();
  }

  // ปุ่ม "+" ข้างคำอธิบายเพิ่มเติม: บันทึก item_desc ปัจจุบันเป็นค่าเริ่มต้นของรายการนี้ใน master (qo_detail_desc)
  addItemDescToMaster(item: any): void {
    if (!item.itemDesc || !item.itemDesc.trim()) {
      this.ms.warning('กรุณาระบุคำอธิบายก่อนเพิ่มเป็นค่าเริ่มต้น');
      return;
    }
    this.sv.addItemDesc(item.itemId, item.itemDesc).subscribe({
      next: () => this.ms.success('ตั้งเป็นค่าเริ่มต้นสำหรับสินค้า/บริการนี้แล้ว'),
      error: (err) => this.ms.error(err.message || 'เกิดข้อผิดพลาด')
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
          this.ms.success(`แนบเอกสารสำเร็จ: ${file.name}`);
        }
        this.loading = false;
      },
      error: (err) => {
        this.ms.error(err.message || 'เกิดข้อผิดพลาดในการอัปโหลด');
        this.loading = false;
      }
    });
    // Clear input
    event.target.value = '';
  }

  deleteContent(index: number): void {
    this.detail?.contents.splice(index, 1);
    this.ms.info('ลบเอกสารออกจากรายการแล้ว');
  }

  validateForm(): boolean {
    if (!this.detail) return false;

    // requirement D124: โหมด revision ต้องกรอกเหตุผลการทำ revision ก่อนบันทึก
    if (this.isRevisionMode && !this.revisionRemark.trim()) {
      this.ms.warning('กรุณาระบุหมายเหตุการทำ Revision');
      return false;
    }

    // Check if at least one item has quantity
    const hasActiveItems = this.detail.items.some(x => x.qty > 0);
    if (!hasActiveItems) {
      this.ms.warning('กรุณากรอกปริมาณสินค้า/บริการอย่างน้อย 1 รายการ');
      return false;
    }

    const hasEndDate = !!this.detail.endDate;
    const hasLeadTime = !!this.detail.leadTime && this.detail.leadTime > 0;

    // requirement B115: ราคามีผลถึง (endDate) หรือ จำนวนวัน (leadTime)
    // ต้องกรอกอย่างใดอย่างหนึ่ง
    if (!hasEndDate && !hasLeadTime) {
      this.ms.warning("กรุณาระบุ 'ราคามีผลถึง' หรือ 'จำนวนวันนับจากวันที่เสนอราคา' อย่างใดอย่างหนึ่ง");
      return false;
    }

    // ต้องเลือกอย่างใดอย่างหนึ่ง — กรอกทั้งคู่พร้อมกันไม่ได้
    if (hasEndDate && hasLeadTime) {
      this.ms.warning("กรุณาระบุ 'ราคามีผลถึง' หรือ 'จำนวนวัน' อย่างใดอย่างหนึ่งเท่านั้น (ไม่กรอกทั้งสองช่อง)");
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
        this.ms.warning("'ราคามีผลถึง' ต้องเป็นวันที่หลังวันที่เสนอราคา");
        return false;
      }
    }

    return true;
  }

  // กดปุ่ม "บันทึก": ถ้าเป็นโหมด revision (เข้าผ่านปุ่ม "+" หน้า list) → สร้าง revision ใหม่
  // ถ้าเป็นโหมดแก้ไขปกติ (เข้าผ่านเลขที่ใบเสนอราคา) → แก้ไข row เดิม ไม่มี popup ถามเหตุผลแล้ว
  openSaveDialog(): void {
    if (!this.validateForm()) return;
    // pattern เดียวกับ QORT05/06: ยืนยันก่อนบันทึกจริง
    this.md.confirm('ต้องการบันทึกข้อมูลหรือไม่?').pipe(
      filter(c => c)
    ).subscribe(() => this.save());
  }

  save(): void {
    if (!this.detail) return;

    this.loading = true;

    if (this.isRevisionMode || !this.detail.qoId) {
      // ทำ revision ใหม่ (หรือเอกสารแรกของลูกค้าใหม่) — ใช้ saveRevision เดิม
      this.detail.revisionRemark = this.revisionRemark;
      this.sv.saveRevision(this.detail).subscribe({
        next: () => {
          this.ms.success('บันทึกข้อมูลสำเร็จ');
          this.loading = false;
          this.router.navigate(['qo/qodt01']);
        },
        error: (err) => {
          this.ms.error(err.message || 'เกิดข้อผิดพลาดในการบันทึกข้อมูล');
          this.loading = false;
        }
      });
    } else {
      // แก้ไขปกติ — update row เดิม ไม่เพิ่ม rev_no
      this.sv.editQo(this.detail).subscribe({
        next: () => {
          this.ms.success('บันทึกข้อมูลสำเร็จ');
          this.loading = false;
          this.router.navigate(['qo/qodt01']);
        },
        error: (err) => {
          this.ms.error(err.message || 'เกิดข้อผิดพลาดในการบันทึกข้อมูล');
          this.loading = false;
        }
      });
    }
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
    this.ms.success('เพิ่มโปรโมชั่นในรายการแล้ว');
    this.triggerPreview();
  }

  // ปุ่ม "ลบ" ในแท็บโปรโมชั่น (requirement ใช้ปุ่มลบแทนการ uncheck "เลือก")
  removePromotion(index: number): void {
    this.detail?.promotions.splice(index, 1);
    this.ms.info('ลบโปรโมชั่นออกจากรายการแล้ว');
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
    this.ms.success('เพิ่มสินค้า/บริการในรายการแล้ว');
    this.triggerPreview();
  }

  back(): void {
    this.router.navigate(['qo/qodt01']);
  }

  // helper เดียวกับ pattern QORT05/06: ดึงข้อความ error จาก backend (รองรับ error ที่มี code/message)
  private getErrorMessage(err: any): string {
    return err?.error?.code ?? err?.error?.message ?? err?.error ?? err?.code ?? err?.message ?? 'เกิดข้อผิดพลาด';
  }

  submitQo(): void {
    if (!this.detail?.qoId) return;
    this.md.confirm('ต้องการยืนยันส่งอนุมัติหรือไม่?').pipe(
      filter(c => c),
      switchMap(() => this.sv.submit(this.detail!.qoId!))
    ).subscribe({
      next: () => {
        this.ms.success('ส่งคำขออนุมัติสำเร็จ');
        this.loadData();
      },
      error: (err) => this.ms.error(this.getErrorMessage(err))
    });
  }

  approveQo(): void {
    if (!this.detail?.qoId) return;
    this.md.confirm('ต้องการอนุมัติใบเสนอราคานี้หรือไม่?').pipe(
      filter(c => c),
      switchMap(() => this.sv.approve(this.detail!.qoId!))
    ).subscribe({
      next: () => {
        this.ms.success('อนุมัติสำเร็จ');
        this.loadData();
      },
      error: (err) => this.ms.error(this.getErrorMessage(err))
    });
  }

  rejectQo(): void {
    if (!this.detail?.qoId) return;
    this.md.confirm('ต้องการส่งกลับใบเสนอราคานี้หรือไม่?').pipe(
      filter(c => c),
      switchMap(() => this.sv.reject(this.detail!.qoId!))
    ).subscribe({
      next: () => {
        this.ms.success('ส่งกลับสำเร็จ');
        this.loadData();
      },
      error: (err) => this.ms.error(this.getErrorMessage(err))
    });
  }

  // เหตุผลการยกเลิก: ใช้ CancelReasonComponent modal เดียวกับ QORT05/06 (รวมยืนยัน + กรอกเหตุผลไว้ที่เดียว)
  openCancelDialog(): void {
    if (!this.detail?.qoId) return;
    this.md.openComponent({
      content: CancelReasonComponent,
      header: 'ยกเลิกใบเสนอราคา',
      size: 30,
      data: { message: 'ต้องการยกเลิกใบเสนอราคานี้หรือไม่?' }
    }).pipe(
      filter((note: string | undefined) => !!note)
    ).subscribe((note: string) => {
      this.sv.cancelQo(this.detail!.qoId!, note).subscribe({
        next: () => {
          this.ms.success('ยกเลิกเรียบร้อย');
          this.loadData();
        },
        error: (err) => this.ms.error(this.getErrorMessage(err))
      });
    });
  }

  openPrintDialog(): void {
    if (!this.detail || !this.detail.arMasterId) return;
    this.loading = true;
    this.sv.detail(this.detail.arMasterId).subscribe({
      next: (printData) => {
        this.loading = false;
        this.showVat = false;
        this.selectedVatType = printData.vatType ?? 'I';
        this.displayPrintDialog = true;
        this.printData = printData;
      },
      error: (err) => {
        this.loading = false;
        this.ms.error('ไม่สามารถโหลดข้อมูลสำหรับพิมพ์รายงานได้');
      }
    });
  }

  confirmPrint(): void {
    this.displayPrintDialog = false;
    this.printDetail(this.showVat, this.selectedVatType);
  }

  printDetail(showVat = false, vatType = 'E'): void {
    if (!this.printData) return;
    const d = this.printData;
    const today = new Date().toLocaleDateString('th-TH', { day: '2-digit', month: '2-digit', year: 'numeric' });

    // เลขที่/วันที่เอกสาร: ใช้ของใบเสนอราคาจริงถ้ามี ไม่งั้น fallback
    const docNo = d.qoNo ? (d.revNo ? `${d.qoNo} (Rev.${d.revNo})` : d.qoNo) : (d.arCode ?? '-');
    const docDate = d.qoDate
      ? new Date(d.qoDate).toLocaleDateString('th-TH', { day: '2-digit', month: '2-digit', year: 'numeric' })
      : today;

    // Build address string
    const addr = [d.addNumber, d.addMoo, d.addSoi, d.addRoad, d.addTumbon, d.addAmphur, d.provinceCode, d.postalCode]
      .filter(Boolean).join(' ');

    // ผู้ติดต่อ (เรียน): ใช้ contact_name ของใบเสนอราคาก่อน แล้วค่อย contact แรกของลูกค้า
    const contact = d.contacts?.[0];
    const contactName = (d.contactNameQo ?? '').trim()
      || (contact ? (contact.contactName ?? '').trim() : '') || '-';

    // Build item rows — ใช้รายการที่ "save จริง" (qoItems) ก่อน ถ้าไม่มีค่อย fallback
    // ไปแฟ้มราคา ตาม requirement sheet "รายงาน": ราคา = u_price_ex, จำนวน = qty
    let priceRows = '';
    let sumPrice = 0;
    const hasSavedQuote = !!(d.qoItems && d.qoItems.length > 0);

    if (hasSavedQuote) {
      d.qoItems!.forEach((it, i) => {
        const lineTotal = it.totalAmt ?? (it.uPriceEx * it.qty);
        sumPrice += lineTotal;
        const name = [it.itemCode, it.itemName].filter(Boolean).join(' ');
        const desc = it.itemDesc ? `<br><span style="margin-left:16px;color:#555">${it.itemDesc}</span>` : '';
        priceRows += `
          <tr>
            <td style="text-align:center;border:1px solid #aaa;padding:6px">${i + 1}</td>
            <td style="border:1px solid #aaa;padding:6px">${name || '-'}${desc}</td>
            <td style="text-align:right;border:1px solid #aaa;padding:6px">${it.uPriceEx.toLocaleString('th-TH', {minimumFractionDigits:2})}</td>
            <td style="text-align:center;border:1px solid #aaa;padding:6px">${it.qty.toLocaleString('th-TH')}</td>
            <td style="text-align:right;border:1px solid #aaa;padding:6px">${lineTotal.toLocaleString('th-TH', {minimumFractionDigits:2})}</td>
          </tr>`;
      });
      // ถ้ามียอดรวมจาก qo_master ใช้ค่านั้น (รวมส่วนลดแล้ว) เป็นยอดสุทธิ
      if (d.totalAmt != null) sumPrice = d.totalAmt;
    } else if (d.priceDetails && d.priceDetails.length > 0) {
      d.priceDetails.forEach((p, i) => {
        sumPrice += (p.exfacPrice ?? 0);
        priceRows += `
          <tr>
            <td style="text-align:center;border:1px solid #aaa;padding:6px">${i + 1}</td>
            <td style="border:1px solid #aaa;padding:6px">${p.plNameTha ?? '-'}<br>
              <span style="margin-left:16px">${p.itemCode ?? ''} ${p.itemName ?? ''}</span>
            </td>
            <td style="text-align:right;border:1px solid #aaa;padding:6px">${p.exfacPrice ? p.exfacPrice.toLocaleString('th-TH', {minimumFractionDigits:2}) : '-'}</td>
            <td style="text-align:center;border:1px solid #aaa;padding:6px">1</td>
            <td style="text-align:right;border:1px solid #aaa;padding:6px">${p.exfacPrice ? p.exfacPrice.toLocaleString('th-TH', {minimumFractionDigits:2}) : '-'}</td>
          </tr>`;
      });
    } else {
      priceRows = `<tr><td colspan="5" style="text-align:center;padding:12px;border:1px solid #aaa">ไม่มีข้อมูลราคา</td></tr>`;
    }
    const vatRate = d.vatRate ?? 7;
    let totalPrice = sumPrice;
    let vat = 0;
    let net = sumPrice;

    if (showVat) {
      if (vatType === 'E') {
        totalPrice = sumPrice;
        vat = totalPrice * (vatRate / 100);
        net = totalPrice + vat;
      } else if (vatType === 'I') {
        net = sumPrice;
        vat = net * (vatRate / (100 + vatRate));
        totalPrice = net - vat;
      } else if (vatType === 'N') {
        totalPrice = sumPrice;
        vat = 0;
        net = sumPrice;
      }
    }

    let totalBlockHtml = '';
    if (showVat) {
      totalBlockHtml = `
      <tr>
        <td class="label-cell">Total Price :</td>
        <td style="text-align:right">${totalPrice.toLocaleString('th-TH', {minimumFractionDigits:2})}</td>
      </tr>
      <tr>
        <td class="label-cell">Vat ${vatRate}% :</td>
        <td style="text-align:right">${vat.toLocaleString('th-TH', {minimumFractionDigits:2})}</td>
      </tr>
      <tr class="net-row">
        <td class="label-cell">Net Price+Vat :</td>
        <td style="text-align:right;font-weight:700">${net.toLocaleString('th-TH', {minimumFractionDigits:2})}</td>
      </tr>`;
    } else {
      totalBlockHtml = `
      <tr class="net-row">
        <td class="label-cell">Total Price :</td>
        <td style="text-align:right;font-weight:700">${sumPrice.toLocaleString('th-TH', {minimumFractionDigits:2})}</td>
      </tr>`;
    }

    // Promotions rows
    let proRows = '';
    if (d.promotions && d.promotions.length > 0) {
      d.promotions.forEach(p => {
        proRows += `<li style="margin-bottom:4px">${p.proNo ?? ''} — ${p.proDescTh ?? ''} (${p.statusName ?? ''})</li>`;
      });
    }

    // Currency rows
    const currList = d.currencies?.map(c => c.currCode).filter(Boolean).join(', ') || '-';

    const logoUrl = window.location.origin + '/assets/layout/images/logo.png';

    const html = `<!DOCTYPE html>
<html lang="th">
<head>
  <meta charset="UTF-8"/>
  <title>ใบเสนอราคา — ${d.arCode}</title>
  <style>
    @import url('https://fonts.googleapis.com/css2?family=Sarabun:wght@400;600;700&display=swap');
    * { box-sizing: border-box; margin: 0; padding: 0; }
    body { font-family: 'Sarabun', 'TH Sarabun New', sans-serif; font-size: 14px; color: #222; background: #fff; }
    .page { width: 210mm; min-height: 297mm; padding: 16mm 18mm; margin: 0 auto; }
    .header-row { display: flex; align-items: center; justify-content: space-between; margin-bottom: 4mm; }
    .company-block { display: flex; align-items: center; gap: 10px; }
    .company-block img { height: 52px; }
    .company-name { font-size: 17px; font-weight: 700; color: #1a3a5c; }
    .doc-title { text-align: center; font-size: 28px; font-weight: 700; letter-spacing: 2px; margin: 4mm 0 6mm; }
    .info-table { width: 100%; border-collapse: collapse; border: 1px solid #888; margin-bottom: 5mm; }
    .info-table td { padding: 4px 8px; vertical-align: top; font-size: 13.5px; }
    .info-table .label { font-weight: 600; white-space: nowrap; }
    .info-table .colon { width: 4px; }
    .divider-row { border-top: 1px solid #888; }
    .intro { margin-bottom: 4mm; font-size: 13.5px; }
    .items-table { width: 100%; border-collapse: collapse; margin-bottom: 3mm; }
    .items-table th { background: #92d050; color: #000; font-weight: 700; border: 1px solid #888; padding: 6px 8px; font-size: 13px; }
    .items-table td { border: 1px solid #888; padding: 6px 8px; font-size: 13px; }
    .total-block { width: 100%; margin-bottom: 5mm; }
    .total-block table { float: right; border-collapse: collapse; width: 280px; }
    .total-block td { padding: 4px 8px; border: 1px solid #888; font-size: 13.5px; }
    .total-block .label-cell { background: #92d050; font-weight: 700; }
    .total-block .net-row td { font-weight: 700; }
    .clearfix::after { content:''; display:table; clear:both; }
    .remark { margin: 4mm 0; font-size: 13px; }
    .remark u { font-weight: 700; }
    .closing { margin: 5mm 0; font-size: 13px; }
    .sig-section { display: flex; justify-content: space-between; margin-top: 18mm; }
    .sig-section:nth-of-type(n) { page-break-inside: avoid; }
    .sig-box { text-align: center; width: 45%; }
    .sig-box .sig-title { font-weight: 700; margin-bottom: 18mm; }
    .sig-box .sig-line { border-top: 1px dotted #333; margin: 0 auto; width: 90%; }
    .sig-box .sig-name { margin-top: 2mm; font-size: 13px; }
    .sig-box .sig-date { margin-top: 4mm; font-size: 13px; }
    .promo-section { margin: 3mm 0; font-size: 13px; }
    @media print {
      body { -webkit-print-color-adjust: exact; print-color-adjust: exact; }
      .page { width: 100%; padding: 10mm 12mm; }
      @page { size: A4 portrait; margin: 0; }
    }
  </style>
</head>
<body>
<div class="page">
  <!-- Company Header -->
  <div class="header-row">
    <div class="company-block">
      <img src="${logoUrl}" alt="Logo" onerror="this.style.display='none'"/>
      <div class="company-name">Khonkaen Softtech Co., Ltd.</div>
    </div>
  </div>

  <!-- Document Title -->
  <div class="doc-title">ใบเสนอราคา</div>

  <!-- Info Table -->
  <table class="info-table">
    <tr>
      <td class="label" style="width:14%">เลขที่</td>
      <td class="colon">:</td>
      <td style="width:36%">${docNo}</td>
      <td class="label" style="width:14%">วันที่</td>
      <td class="colon">:</td>
      <td>${docDate}</td>
    </tr>
    <tr class="divider-row">
      <td class="label">ชื่อลูกค้า</td>
      <td class="colon">:</td>
      <td>${d.arNameTha ?? '-'}</td>
      <td class="label">สกุลเงิน</td>
      <td class="colon">:</td>
      <td>${currList}</td>
    </tr>
    <tr class="divider-row">
      <td class="label">ที่อยู่</td>
      <td class="colon">:</td>
      <td>${addr || '-'}</td>
      <td class="label">โทรศัพท์</td>
      <td class="colon">:</td>
      <td>${d.phoneNo ?? '-'}</td>
    </tr>
    <tr class="divider-row">
      <td class="label">เรียน</td>
      <td class="colon">:</td>
      <td>${contactName}</td>
      <td class="label">อีเมล</td>
      <td class="colon">:</td>
      <td>${contact?.email ?? d.faxNo ?? '-'}</td>
    </tr>
  </table>

  <!-- Intro -->
  <div class="intro">
    บริษัทฯ มีความยินดีขอเสนอราคาสินค้า ดังรายละเอียดต่อไปนี้
  </div>

  <!-- Items Table -->
  <table class="items-table">
    <thead>
      <tr>
        <th style="width:6%;text-align:center">ลำดับที่</th>
        <th style="text-align:left">รายการ</th>
        <th style="width:16%;text-align:right">ราคาต่อหน่วย (บาท)</th>
        <th style="width:8%;text-align:center">จำนวน</th>
        <th style="width:16%;text-align:right">ราคารวม (บาท)</th>
      </tr>
    </thead>
    <tbody>
      ${priceRows}
    </tbody>
  </table>

  <!-- Totals -->
  <div class="total-block">
    <table>
      ${totalBlockHtml}
    </table>
  </div>
  <div class="clearfix"></div>

  ${proRows ? `<div class="promo-section"><u><b>โปรโมชันที่ใช้ได้ :</b></u><ul style="margin-left:20px;margin-top:4px">${proRows}</ul></div>` : ''}

  <!-- Remark -->
  <div class="remark">
    <u>หมายเหตุ :</u>&nbsp;&nbsp;การเสนอราคานี้ไม่รวมค่าจัดทำเอกสารและการอบรม<br>
    &emsp;&emsp;&emsp;&emsp;&nbsp;&nbsp;ข้อมูลเพิ่มเติมเกี่ยวกับขอบเขตการทำงานตามเอกสารแนบในหน้าถัดไป
  </div>

  <!-- Closing -->
  <div class="closing">
    ทางบริษัทฯ ใคร่ขอขอบพระคุณในความสนใจของท่าน และหวังเป็นอย่างยิ่งว่าเอกสารดังกล่าวจะได้รับการพิจารณาจากท่านเป็นอย่างดี
  </div>

  <!-- Signatures -->
  <div class="sig-section">
    <div class="sig-box">
      <div class="sig-title">Order Confirm by</div>
      <div class="sig-line"></div>
      <div class="sig-name">บริษัท สำนักงานณรงค์การบัญชี (2518) จำกัด</div>
      <div class="sig-date">........../........../...........</div>
    </div>
    <div class="sig-box">
      <div class="sig-title">Proposed by</div>
      <div class="sig-line"></div>
      <div class="sig-name">${d.salesPreparedBy ?? d.empId ?? '................................................................'}</div>
      <div class="sig-date">${today}</div>
    </div>
  </div>
</div>
<script>window.onload = function(){ window.print(); }</script>
</body>
</html>`;

    const win = window.open('', '_blank', 'width=900,height=700');
    if (win) {
      win.document.write(html);
      win.document.close();
    }
  }
}

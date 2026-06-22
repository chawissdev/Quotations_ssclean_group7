import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Qodt01Service } from '../qodt01.service';
import { QoMasterDetailDTO } from '@app/models/qo/qo-qodt01.model';
import { ContentUploadService } from '@app/shared/services/content-upload.service';
import { AttachmentType, Category } from '@app/shared/types/data.types';
import { MessageService } from 'primeng/api';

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

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private sv: Qodt01Service,
    private uploadService: ContentUploadService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.arMasterId = this.route.snapshot.paramMap.get('id') ?? '';
    if (this.arMasterId) {
      this.loadData();
    }
  }

  loadData(): void {
    this.loading = true;
    this.sv.qoMasterDetail(this.arMasterId).subscribe({
      next: (data) => {
        this.detail = data;
        this.loading = false;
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

  onPriceChange(item: any): void {
    // Automatically set revision flag if offer price is different from price list price
    if (item.uPriceEx !== item.uPriceList) {
      item.revisionFlag = true;
    }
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

  back(): void {
    this.router.navigate(['qo/qodt01']);
  }
}

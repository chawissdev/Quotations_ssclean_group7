// Angular models สำหรับ QORT05/06/07

export type PriceStatus = 'N' | 'W' | 'A' | 'C' | 'R';
export type PriceRowState = 0 | 1 | 2 | 3; // Normal, Add, Edit, Delete

export interface QoPriceListDTO {
  plId: string;
  plCode: string;
  revNo: number;
  plType?: string;
  plTypeName?: string;
  plNameTha?: string;
  plNameEng?: string;
  plName?: string; // ชื่อแฟ้มราคาตามภาษาที่เลือก (backend เลือกให้แล้ว) — ใช้แสดงในตาราง list
  currCode?: string;
  vatType?: string;
  vatTypeName?: string;
  startDate?: string;
  endDate?: string;
  status?: PriceStatus;
  isMaxRev?: boolean;
  canNewRevision?: boolean;
}

export interface QoPriceDetailHeaderDTO {
  plId: string;
  plCode?: string;
  revNo?: number;
  plType?: string;
  stdType?: string;
  plNameTha?: string;
  plNameEng?: string;
  currCode?: string;
  vatType?: string;
  startDate?: string;
  endDate?: string;
  customerCond?: string;
  status?: string;
  remark?: string;
  note?: string;
  confirmBy?: string;
  confirmDate?: string;
  updatedBy?: string;
  updatedDate?: string;
  isMaxRev?: boolean;
  // โหมดสร้าง revision ใหม่จาก QORT07 (กดปุ่ม "+") — header ยังไม่ถูกบันทึกลง DB (plId ว่าง)
  isRevision?: boolean;
  sourcePlId?: string;
  items: QoPriceItemDTO[];
  customers: QoPriceArDTO[];
}

export interface QoPriceItemDTO {
  plDetailId: string;
  itemId: number;
  itemCode?: string;
  itemName?: string;
  productType?: string;
  ratioSetupId?: number | null;   // null = ไม่มีหน่วยนับ (บริการ)
  ratioSetupName?: string;
  unitId?: number | null;
  exfacPrice?: number;
  origExfacPrice?: number;   // snapshot ราคาเดิม (frontend only) ใช้คืนค่าเมื่อสลับ flag ออกจาก "ปรับราคา"
  lineStatus?: string;
  revisionFlag?: string;
  approveBy?: string;
  approveDate?: string;
  rowState: PriceRowState;
}

export interface QoPriceArDTO {
  plArId: string;
  arCode?: string;
  arName?: string;
  revisionFlag?: string;
  custCond?: string;   // เงื่อนไขรายแถว: '1'=เฉพาะลูกค้านี้, '2'=ยกเว้นลูกค้านี้ (เซ็ตจาก customerCond ตอนเพิ่ม)
  rowState: PriceRowState;
}

export interface QoPriceMasterData {
  ddlPlType: { value: string; text: string }[];
  ddlVatType: { value: string; text: string }[];
  ddlCurrency: { value: string; text: string }[];
  ddlCustomer: { value: string; text: string }[];
  ddlPriceList: { value: string; text: string }[];
}

export type PTagSeverity = 'success' | 'info' | 'warning' | 'danger' | 'secondary' | 'contrast';

// คืน translate key ของสถานะแฟ้มราคา ตาม su.program_label (field_name = StatusN/W/A/C/R)
// program = 'QORT05' | 'QORT06' | 'QORT07' — ใช้ pattern เดียวกับ QORT03 (label.{program}.{field})
// หมายเหตุ: ใน DB ปัจจุบัน StatusN/W/A/C/R มีครบเฉพาะ QORT05/QORT06 — QORT07 ให้ map ไปใช้ key ของ QORT05
export function priceStatusLabelKey(status: string | undefined | null, program: 'QORT05' | 'QORT06' | 'QORT07' = 'QORT05'): string {
  const prog = program === 'QORT07' ? 'QORT05' : program;   // QORT07 ไม่มี Status label ของตัวเอง → ใช้ของ QORT05
  switch (status) {
    case 'N': return `label.${prog}.StatusN`;
    case 'W': return `label.${prog}.StatusW`;
    case 'A': return `label.${prog}.StatusA`;
    case 'C': return `label.${prog}.StatusC`;
    case 'R': return `label.${prog}.StatusR`;
    default:  return '';
  }
}

// ตัวเลือก revision_flag (การแก้ไข) ที่ผู้ใช้เลือกได้รายบรรทัด ในโหมดสร้าง revision
//   N = คงเดิม, E = ปรับราคา, D = ยกเลิก  (A = เพิ่ม ถูกตั้งให้อัตโนมัติตอนกด "+เพิ่ม" แก้ไม่ได้)
export const REVISION_FLAG_OPTIONS: { value: string; labelKey: string }[] = [
  { value: 'N', labelKey: 'label.QORT07.RevFlagKeep' },
  { value: 'E', labelKey: 'label.QORT07.RevFlagAdjust' },
  { value: 'D', labelKey: 'label.QORT07.RevFlagCancel' },
];

// คืน translate key ของ revision_flag (ใช้แสดงชื่อการแก้ไขใน p-tag / dropdown)
export function revisionFlagLabelKey(flag: string | undefined | null): string {
  switch (flag) {
    case 'N': return 'label.QORT07.RevFlagKeep';
    case 'E': return 'label.QORT07.RevFlagAdjust';
    case 'D': return 'label.QORT07.RevFlagCancel';
    case 'A': return 'label.QORT07.RevFlagAdd';
    default:  return '';
  }
}

export function priceStatusSeverity(status: string | undefined | null): PTagSeverity {
  switch (status) {
    case 'N': return 'secondary';   // บันทึก (Draft)
    case 'W': return 'warning';     // รออนุมัติ
    case 'A': return 'success';     // อนุมัติ
    case 'C': return 'danger';      // ยกเลิก
    case 'R': return 'danger';      // ส่งกลับ
    default:  return 'secondary';
  }
}

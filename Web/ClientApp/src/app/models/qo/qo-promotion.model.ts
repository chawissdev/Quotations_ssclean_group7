// models/qo/qo-promotion.model.ts

// ประเภทโปรโมชัน
export interface QoProType {
  proTypeId: string;
  proTypeName: string;
  proType?: number;   // รหัสประเภท: 1=ส่วนลด, 2=แถม, 3=Promotion Price (ใช้คุม card ไม่ผูกกับชื่อ/ภาษา)
}

// รหัสประเภทโปรโมชัน (คงที่ ไม่ขึ้นกับภาษา)
export enum PromoTypeCode {
  Discount = 1,        // ส่วนลด
  Free = 2,            // แถม
  PromotionPrice = 3,  // Promotion Price
}

// Master (qo_pro_master)
export interface QoProMasterListDTO {
  proId: string;          // ตรงกับ backend QoProListDTO.ProId
  proNo: string;
  proRev: number;
  isMaxRev: boolean;
  proDescTh: string;
  proDescEn?: string;
  proDescName?: string;   // ชื่อโปรตามภาษาผู้ใช้ (backend เลือก th/en ให้แล้ว) — ใช้แสดงในตาราง
  proTypeId: string;
  proTypeName?: string;   // ตามภาษาผู้ใช้
  startDate?: string;
  endDate?: string;
  currCode?: string;
  status: string;         // N=บันทึก, W=รอยืนยัน, R=ส่งกลับ, C=ยกเลิก, A=อนุมัติ
  active?: boolean;       // computed: status != 'C'
  approveBy?: string;     // ตรงกับ backend ApproveBy
  approveDate?: string;   // ApproveDate
  expiredBy?: string;     // ExpiredBy
  expiredDate?: string;   // ExpiredDate
  expiredRemark?: string; // ExpiredRemark
}

export interface QoProMasterDetailDTO {
  proId: string;          // ตรงกับ backend QoProHeaderDTO.ProId
  isRevision?: boolean;   // โหมดสร้าง revision (ปุ่ม "+"): true = ยังไม่บันทึก DB
  sourceProId?: string;   // ใบต้นฉบับที่จะ clone ตอน Save
  proNo: string;
  proRev: number;
  isMaxRev: boolean;
  proDescTh: string;
  proDescEn?: string;
  proTypeId: string;
  proTypeName?: string;
  startDate?: string;
  endDate?: string;
  currCode?: string;
  baseOn?: string;        // Q=ปริมาณ, A=มูลค่าสินค้า
  allFg?: boolean;        // ส่วนลดท้ายบิล
  collectStatus?: boolean;// ประเภทการลด: false=ชั้นเดียว, true=สะสมขั้นบันได
  itemCond?: number;      // 0=ทุกรายการ, 1=เฉพาะรายการ, 2=ยกเว้นรายการ
  minBuyAmt?: number;
  maxBuyAmt?: number;
  maxProAmt?: number;
  excceptProitem?: boolean;
  freeLink?: boolean;
  remark?: string;
  status: string;
  active?: boolean;       // computed: status != 'C'
  approveBy?: string;     // ตรงกับ backend ApproveBy
  approveDate?: string;   // ApproveDate
  updatedBy?: string;     // ผู้ปรับปรุงล่าสุด (audit field จาก EntityBase)
  updatedDate?: string;   // วันที่ปรับปรุงล่าสุด
  expiredReason?: string;
  expiredBy?: string;
  expiredDate?: string;
  expiredRemark?: string;

  // Tab ลูกค้า (qo_pro_ar)
  customerCond: number;   // 0=ทุกลูกค้า, 1=เฉพาะบางลูกค้า, 2=ยกเว้นลูกค้า
  customers: QoProArDTO[];

  // เงื่อนไขโปรโมชัน (qo_pro_cond)
  conditions: QoProCondDTO[];

  // รายการสินค้า (qo_pro_detail)
  details: QoProDetailDTO[];
}

// ลูกค้า (qo_pro_ar)
export interface QoProArDTO {
  proArId: string;
  arCode: string;
  arNameTha?: string;
  arName?: string;          // ชื่อลูกค้าที่เติมจาก master.customers (qo_pro_ar ไม่เก็บชื่อ)
  revisionFlag?: string;    // โหมด revision (QORT11): N=คงเดิม, E=ปรับราคา, D=ยกเลิก, A=เพิ่ม
  rowState: RowState;
}

// เงื่อนไขโปรโมชัน (qo_pro_cond)
export interface QoProCondDTO {
  proCondId: string;
  volumeUnit?: string;    // ฟิลด์ใหม่ (ตรงกับ backend VolumeUnit)
  fromQty: number;
  toQty: number;
  baseEvery?: number;
  discAmt: number;
  discType: number;       // 1=จำนวนเงิน, 2=Percent
  baseMultiple?: boolean; // map กับ backend [JsonPropertyName("baseMultiple")] BaseMulti
  condDescription?: string;
  // สำหรับ Card แถม
  flagEvery?: boolean;    // "ทุก ๆ การซื้อ" (ตรงกับ backend FlagEvery)
  freeQty?: number;
  revisionFlag?: string;  // โหมด revision (QORT11)
  rowState: RowState;
}

// รายการสินค้า (qo_pro_detail)
export interface QoProDetailDTO {
  proDetId: string;       // ตรงกับ backend QoProDetailItemDTO.ProDetId
  proItemType: number;    // 1=สินค้าที่ซื้อ, 2=สินค้าแถม
  itemId?: number;        // backend int? — ห้ามเป็น string
  itemName?: string;
  umsCode?: string;
  packSizeId?: number;
  // --- ฟิลด์ Promotion Price (ตรงกับ backend) ---
  fobPrice?: number;
  cifPrice?: number;
  exwPrice?: number;
  maxQty?: number;
  // -----------------------------------------------
  qty?: number;
  active?: boolean;
  freeLinkSeq?: number;   // Link# สำหรับแถม 1:1
  revisionFlag?: string;  // โหมด revision (QORT11)
  rowState: RowState;
}

// Master data (ดึงจาก DB จริง — แหล่งเดียวกับ QORT05)
export interface QoProMasterData {
  proTypes: QoProType[];
  currencies: { currCode: string; currNameTh: string; currDisplay: string }[];
  customers: { customerCode: string; customerNameTh: string }[];
}

export enum RowState {
  Normal = 0,
  Add = 1,
  Edit = 2,
  Delete = 3,
}

// ===== สถานะโปรโมชัน (p-tag) — pattern เดียวกับ qo-price.model =====
export type PTagSeverity = 'success' | 'info' | 'warning' | 'danger' | 'secondary' | 'contrast';

// คืน translate key ของสถานะโปรโมชัน ตาม su.program_label (field_name = StatusN/W/A/C/R)
// ใน DB ตอนนี้ StatusN/W/A/C/R มีครบเฉพาะ QORT10 — โปรโมชันทุกหน้า (QORT09/10/11) ใช้ status
// ตัวเดียวกัน (qo_pro_master.status) จึงใช้ key ของ QORT10 ร่วมกันได้เลย (pattern เดียวกับที่
// QORT07 ใช้ label.QORT05.StatusX ใน priceStatusLabelKey)
export function promoStatusLabelKey(status: string | undefined | null): string {
  switch (status) {
    case 'N': return 'label.QORT10.StatusN';
    case 'W': return 'label.QORT10.StatusW';
    case 'A': return 'label.QORT10.StatusA';
    case 'C': return 'label.QORT10.StatusC';
    case 'R': return 'label.QORT10.StatusR';
    default:  return '';
  }
}

// @deprecated ใช้ promoStatusLabelKey ร่วมกับ | translate แทน — ฟังก์ชันนี้คืนข้อความไทย hardcode
// ตรงๆ ไม่ผ่าน i18n เก็บไว้เผื่อโค้ดที่อื่นยังอ้างอิงอยู่ แต่ไม่ควรใช้เพิ่มแล้ว
export function promoStatusLabel(status: string | undefined | null): string {
  switch (status) {
    case 'N': return 'บันทึก';
    case 'W': return 'รออนุมัติ';
    case 'A': return 'อนุมัติ';
    case 'C': return 'ยกเลิก';
    case 'R': return 'ส่งกลับ';
    default:  return '';
  }
}

export function promoStatusSeverity(status: string | undefined | null): PTagSeverity {
  switch (status) {
    case 'N': return 'secondary';   // บันทึก (Draft)
    case 'W': return 'warning';     // รออนุมัติ
    case 'A': return 'success';     // อนุมัติ
    case 'C': return 'danger';      // ยกเลิก
    case 'R': return 'danger';      // ส่งกลับ
    default:  return 'secondary';
  }
}

// revision_flag (การแก้ไข) รายบรรทัด ตอนแก้ไขโปร (QORT11) — คืน translate key ใช้กับ | translate
// pattern เดียวกับ promoStatusLabelKey / revisionFlagLabelKey ของแฟ้มราคา (qo-price.model.ts)
// ผูกกับ | translate ในเทมเพลตตรง ๆ (ไม่ใช้ translate.instant ครั้งเดียวตอน constructor) เพื่อให้
// ป้ายเปลี่ยนภาษาได้ทันทีตอนสลับภาษา โดยไม่ต้อง subscribe onLangChange เอง
export function promoRevisionFlagLabelKey(flag: string | undefined | null): string {
  switch (flag) {
    case 'N': return 'label.QORT09.RevFlagKeep';
    case 'E': return 'label.QORT09.RevFlagAdjust';
    case 'D': return 'label.QORT09.RevFlagCancel';
    case 'A': return 'label.QORT09.RevFlagAdd';
    default:  return '';
  }
}

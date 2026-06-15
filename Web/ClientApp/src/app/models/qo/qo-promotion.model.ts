// models/qo/qo-promotion.model.ts

// ประเภทโปรโมชัน
export interface QoProType {
  proTypeId: string;
  proTypeName: string;
}

// Master (qo_pro_master)
export interface QoProMasterListDTO {
  proMasterId: string;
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
  status: string;         // N=บันทึก, W=รอยืนยัน, R=ส่งกลับ, C=ยกเลิก, A=อนุมัติ
  preparedBy?: string;
  preparedDate?: string;
  approvedBy?: string;
  approvedDate?: string;
}

export interface QoProMasterDetailDTO {
  proMasterId: string;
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
  status: string;
  preparedBy?: string;
  preparedDate?: string;
  approvedBy?: string;
  approvedDate?: string;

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
  rowState: RowState;
}

// เงื่อนไขโปรโมชัน (qo_pro_cond)
export interface QoProCondDTO {
  proCondId: string;
  fromQty: number;
  toQty: number;
  baseEvery?: number;
  discAmt: number;
  discType: number;       // 1=จำนวนเงิน, 2=Percent
  baseMultiple?: boolean;
  condDescription?: string;
  // สำหรับ Card แถม
  freeQty?: number;
  baseMul?: number;
  rowState: RowState;
}

// รายการสินค้า (qo_pro_detail)
export interface QoProDetailDTO {
  proDetailId: string;
  proItemType: number;    // 1=สินค้าที่ซื้อ, 2=สินค้าแถม
  itemId: string;
  itemName?: string;
  umsCode?: string;
  packSizeId?: number;
  qty?: number;
  active?: boolean;
  freeLinkSeq?: number;   // Link# สำหรับแถม 1:1
  rowState: RowState;
}

// Master data
export interface QoProMasterData {
  proTypes: QoProType[];
  currencies: { currCode: string; currName: string }[];
}

export enum RowState {
  Normal = 0,
  Add = 1,
  Edit = 2,
  Delete = 3,
}

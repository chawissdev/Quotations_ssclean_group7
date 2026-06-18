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
  currCode?: string;
  vatType?: string;
  vatTypeName?: string;
  startDate?: string;
  endDate?: string;
  status?: PriceStatus;
  statusName?: string;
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
}

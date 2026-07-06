export interface Qodt01ListQuery {
  soSubtypeId?: string;
  paymentCode?: string;
  arCodeFrom?: string;
  arCodeTo?: string;
  salesIdFrom?: string;
  salesIdTo?: string;
  statusFrom?: string;
  statusTo?: string;
  quoteNumber?: string;
  onlyRevision?: boolean;
}

export interface QoQodt01ListDTO {
  // ข้อมูลใบเสนอราคา (qo_master)
  qoId?: string;
  qoNo?: string;
  revNo?: number;
  maxRevNo?: number;
  qoSubType?: string;
  endDate?: Date | string;
  approvedBy?: string;
  approvedDate?: Date | string;
  status?: string;
  statusName?: string;
  isRevision?: boolean;
  isMaxRev?: boolean; // revision ล่าสุดของใบนี้ — ใช้คุมปุ่ม "สร้าง revision" ให้ขึ้นเฉพาะแถวล่าสุด
  // ข้อมูลลูกค้า (qo_ar_master)
  arMasterId: string;
  arCode: string;
  arNameTha?: string;
  arName?: string; // ชื่อลูกค้าตามภาษาที่เลือก (backend เลือกให้แล้ว) — ใช้แสดงในตาราง list
  salesId?: string;
  paymentCode?: string;
  soSubtypeId?: string;
  countryFlag?: string;
}

export interface QoQodt01DetailDTO {
  arMasterId: string;
  ouCode: string;
  arCode: string;
  prefixCode?: string;
  arNameTha?: string;
  arNameEng?: string;
  shortName?: string;
  arStatus?: string;
  arStatusName?: string;
  arType?: string;
  mainArCode?: string;
  groupCode?: string;
  countryFlag?: string;
  typeCode?: string;
  receiveTypeCode?: string;
  effective?: Date | string;
  refDoctype?: string;
  taxId?: string;
  idCard?: string;
  registerLimit?: number;
  address?: string;
  addNumber?: string;
  addMoo?: string;
  addBuilding?: string;
  addSoi?: string;
  addRoad?: string;
  addTumbon?: string;
  addAmphur?: string;
  provinceCode?: string;
  postalCode?: string;
  countryCode?: string;
  phoneNo?: string;
  faxNo?: string;
  webSite?: string;
  facebook?: string;
  lineid?: string;
  vatType?: string;
  vatRate?: number;
  zoneCode?: string;
  zoneGroupCode?: string;
  salesGroup?: string;
  soMaintypeId?: string;
  soSubtypeId?: string;
  headSalesId?: string;
  salesId?: string;
  salesType?: string;
  incoterms?: string;
  incotermsRemark?: string;
  logtypeCode?: string;
  paymentCode?: string;
  creditCode?: string;
  creditLimit?: number;
  billingMethod?: string;
  billing?: string;
  billingOuCode?: string;
  empId?: string;
  salesPreparedBy?: string;
  salesPreparedDate?: Date | string;
  salesApprovedBy?: string;
  salesApprovedDate?: Date | string;
  salesRejectBy?: string;
  salesRejectDate?: Date | string;
  rejectReason?: string;
  rejectRemark?: string;
  arRemark?: string;
  active?: boolean;

  contacts: QoQodt01ContactDTO[];
  deliveries: QoQodt01DeliveryDTO[];
  invoiceAddr?: QoQodt01InvoiceAddrDTO;
  currencies: QoQodt01CurrencyDTO[];
  priceDetails: QoQodt01PriceDetailDTO[];
  promotions: QoQodt01PromotionDTO[];
  contents: QoQodt01ContentDTO[];

  // ใบเสนอราคา revision ล่าสุด (สำหรับพิมพ์รายงาน)
  qoNo?: string;
  revNo?: number;
  qoDate?: Date | string;
  endDate?: Date | string;
  leadTime?: number;
  qoTitle?: string;
  qoRemark?: string;
  letterClosing?: string;
  paymentDetail?: string;
  deliveryDetail?: string;
  contactNameQo?: string;
  grossAmt?: number;
  totDiscAmt?: number;
  netAmt?: number;
  totalAmt?: number;
  qoItems?: QoQodt01QoItemDTO[];
}

export interface QoQodt01QoItemDTO {
  itemId: number;
  itemCode?: string;
  itemName?: string;
  itemDesc?: string;
  uPriceEx: number;
  uPriceList?: number;
  qty: number;
  totalAmt: number;
}

export interface QoQodt01ContactDTO {
  arContactId: string;
  arMasterId: string;
  ouCode: string;
  arCode: string;
  contactSeq?: number;
  contactName?: string;
  position?: string;
  phoneNo?: string;
  email?: string;
  isDefault?: boolean;
  contactFlag?: number;
}

export interface QoQodt01DeliveryDTO {
  arDeliveryId: string;
  arMasterId: string;
  ouCode: string;
  arCode: string;
  deliverySeq?: number;
  contactName?: string;
  isDefault?: boolean;
  addNumber?: string;
  addMoo?: string;
  addBuilding?: string;
  addSoi?: string;
  addRoad?: string;
  addTumbon?: string;
  addAmphur?: string;
  provinceCode?: string;
  postalCode?: string;
  countryCode?: string;
  address?: string;
  phoneNo?: string;
  faxNo?: string;
  dischargePort?: string;
  destinationPort?: string;
}

export interface QoQodt01InvoiceAddrDTO {
  arInvoiceAddrId: string;
  arMasterId: string;
  ouCode: string;
  arCode: string;
  addrSeq?: number;
  contactName?: string;
  isDefault?: boolean;
  addNumber?: string;
  addMoo?: string;
  addBuilding?: string;
  addSoi?: string;
  addRoad?: string;
  addTumbon?: string;
  addAmphur?: string;
  provinceCode?: string;
  postalCode?: string;
  countryCode?: string;
  address?: string;
  phoneNo?: string;
  faxNo?: string;
}

export interface QoQodt01CurrencyDTO {
  arCurrencyId: string;
  arMasterId: string;
  ouCode: string;
  seq?: number;
  arCode: string;
  currCode?: string;
  isDefault?: boolean;
}

export interface QoQodt01PriceDetailDTO {
  plCode?: string;
  plNameTha?: string;
  plType?: string;
  itemId?: number;
  itemCode?: string;
  itemName?: string;
  productType?: string;
  exfacPrice?: number;
  startDate?: Date | string;
  endDate?: Date | string;
  lineStatus?: string;
}

export interface QoQodt01PromotionDTO {
  proId: string;
  proNo?: string;
  proRev: number;
  proDescTh?: string;
  proDescEn?: string;
  startDate: Date | string;
  endDate: Date | string;
  status?: string;
  statusName?: string;
  currCode?: string;
  proType?: string;
  items?: QoQodt01PromotionItemDTO[];
}

export interface QoQodt01PromotionItemDTO {
  itemId?: number;
  itemCode?: string;
  itemName?: string;
  proItemType?: number;
}

export interface QoQodt01ContentDTO {
  id: number;
  name?: string;
  path?: string;
  container?: string;
  size: number;
  createdBy?: string;
}

export interface QoMasterDetailDTO {
  arMasterId: string;
  arCode: string;
  arNameTha?: string;
  arName?: string; // ชื่อลูกค้าตามภาษาที่เลือก (backend เลือกให้แล้ว) — ใช้แสดงในหน้ารายละเอียด
  qoId?: string;
  qoNo?: string;
  revNo: number;
  maxRevNo?: number;
  qoSubType?: string;
  qoSubTypeName?: string;
  status?: string;
  statusName?: string;
  note?: string;
  qoRemark?: string;
  revisionRemark?: string;
  staffCode?: string;
  staffName?: string;
  plCode?: string;
  plNameTha?: string;
  paymentCode?: string;
  currCode?: string;
  showVat?: boolean;
  vatType?: string;
  plId?: string;
  // editable fields ตาม requirement (B54-B80, B115)
  qoDate?: Date | string;
  endDate?: Date | string;
  leadTime?: number;
  paymentDetail?: string;
  deliveryDetail?: string;
  contactName?: string;
  qoTitle?: string;
  letterClosing?: string;
  // สรุปยอด/ส่วนลด (จาก qo_master) — แสดงด้านล่างกล่องแท็บ
  grossAmt?: number;
  discRate?: number;
  discAmt?: number;
  totDiscAmt?: number;
  netAmt?: number;
  totalAmt?: number;
  items: QoDetailItemDTO[];
  promotions: QoDetailProDTO[];
  contents: QoDetailContentDTO[];
}

export interface QoDetailItemDTO {
  qoDetId?: string;
  itemId: number;
  itemCode?: string;
  itemName?: string;
  productType?: string;
  ratioSetupId?: number;
  ratioSetupName?: string;
  unitId: number;
  unitCode?: string;
  unitName?: string;
  uPriceList: number;
  uPriceEx: number;
  qty: number;
  netAmt: number;
  itemDesc?: string;
  revisionFlag?: boolean;
  plId: string;
}

export interface QoDetailProDTO {
  qoProId?: string;
  proId: string;
  proNo?: string;
  proDescTh?: string;
  proDescEn?: string;
  startDate: Date | string;
  endDate: Date | string;
  currCode?: string;
  status?: string;
  statusName?: string;
  proType?: string;
  selected: boolean;
  revisionFlag?: boolean;
}

export interface QoDetailContentDTO {
  qoContentId?: string;
  seq: number;
  contentId: number;
  contentDesc?: string;
  fileName?: string;
  filePath?: string;
  revisionFlag?: boolean;
}

// preview ส่วนลดทันทีตอนเลือก/ลบโปรโมชั่น (ไม่ต้องรอกด "บันทึก")
export interface PreviewDiscountResult {
  grossAmt: number;
  discRate: number;
  discAmt: number;
  totDiscAmt: number;
  promoPrices?: PromoPriceItem[];
  freeGoods?: FreeGoodItem[];
}

export interface PromoPriceItem {
  itemId: number;
  promoQty: number;
  promoPrice: number;
}

export interface FreeGoodItem {
  itemId: number;
  itemCode?: string;
  itemName?: string;
  qty: number;
  unitId: number;
  unitCode?: string;
  unitName?: string;
  uPriceList: number;
  ratioSetupName?: string;
}

export interface CustomerForNewQuote {
  arMasterId: string;
  arCode: string;
  arNameTha?: string;
  displayName: string;
}


export interface AvailablePriceList {
  plId: string;
  plCode: string;
  revNo?: number;
  plNameTha?: string;
  plNameEng?: string;
  customerCond?: string;
  displayName?: string;
}

export interface AvailableGood {
  itemId: number;
  itemCode?: string;
  itemName?: string;
  productType?: string;
  ratioSetupId?: number;
  ratioSetupName?: string;
  unitId: number;
  unitCode?: string;
  unitName?: string;
  exfacPrice: number;
  plId: string;
  plCode?: string;
  plNameTha?: string;
  displayName: string;
}

export interface AvailableUnit {
  unitId: number;
  unitCode?: string;
  unitName?: string;
  displayName: string;
}

export interface AvailablePromotion {
  proId: string;
  proNo?: string;
  proDescTh?: string;
  proDescEn?: string;
  startDate: Date | string;
  endDate: Date | string;
  currCode?: string;
  status?: string;
  statusName?: string;
  proType?: string;
}

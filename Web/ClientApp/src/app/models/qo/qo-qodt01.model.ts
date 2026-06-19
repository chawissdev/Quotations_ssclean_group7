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
  arMasterId: string;
  arCode: string;
  arNameTha?: string;
  soSubtypeId?: string;
  paymentCode?: string;
  salesId?: string;
  arStatus?: string;
  arStatusName?: string;
  countryFlag?: string;
  isRevision?: boolean;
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
  qoId?: string;
  qoNo?: string;
  revNo: number;
  qoSubType?: string;
  status?: string;
  statusName?: string;
  note?: string;
  qoRemark?: string;
  revisionRemark?: string;
  staffCode?: string;
  paymentCode?: string;
  currCode?: string;
  showVat?: boolean;
  vatType?: string;
  plId?: string;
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
  unitId: number;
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

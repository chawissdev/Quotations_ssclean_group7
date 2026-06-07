// Angular/models/qo/qo-ar.model.ts
// TypeScript models สำหรับ QORT03/04

export type ArStatus = 'N' | 'S' | 'W' | 'A' | 'R';

export interface QoArListDTO {
  arMasterId: number;
  arCode: string;
  arNameTha?: string;
  arNameEng?: string;
  salesId?: string;
  salesName?: string;
  salesGroup?: string;
  salesGroupName?: string;
  zoneCode?: string;
  empId?: string;
  billingMethod?: string;
  arStatus?: ArStatus;
  arStatusName?: string;
  salesApprovedDate?: string;
  active?: boolean;
  soMaintypeName?: string;
  refDoctype?: string;
  taxId?: string;
  idCard?: string;
  phoneNo?: string;
}

export interface QoArDetailDTO {
  arMasterId: number;
  arCode: string;
  prefixCode?: string;
  arNameTha?: string;
  arNameEng?: string;
  shortName?: string;
  arStatus?: ArStatus;
  countryFlag?: string;
  effective?: string;
  typeCode?: string;
  groupCode?: string;
  refDoctype?: string;
  taxId?: string;
  idCard?: string;
  registerLimit?: number;
  arRemark?: string;
  active?: boolean;
  // ที่อยู่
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
  webSite?: string;
  facebook?: string;
  lineid?: string;
  // การขาย
  vatType?: string;
  vatRate?: number;
  zoneCode?: string;
  salesGroup?: string;
  soMaintypeId?: number;
  soSubtypeId?: number;
  headSalesId?: string;
  salesId?: string;
  incoterms?: string;
  incotermsRemark?: string;
  logtypeCode?: string;
  stdPricelist?: string;
  // TAB บัญชี
  receiveTypeCode?: string;
  empId?: string;
  // การชำระ
  paymentCode?: string;
  creditCode?: string;
  creditLimit?: number;
  billingMethod?: string;
  billing?: string;
  salesApprovedBy?: string;
  salesApprovedDate?: string;
  // Sub-tables
  contacts: QoArContactDTO[];
  emergencyContacts: QoArContactDTO[];
  currencies: QoArCurrencyDTO[];
  deliveries: QoArDeliveryDTO[];
  invoiceAddresses: QoArInvoiceAddrDTO[];
}

export interface QoArContactDTO {
  arContactId: number;
  contactName?: string;
  position?: string;
  phoneNo?: string;
  email?: string;
  birthDate?: string;
  gender?: string;
  religion?: string;
  isDefault?: boolean;
  contactFlag?: number;
  rowState?: 'Normal' | 'Add' | 'Edit' | 'Delete';
}

export interface QoArCurrencyDTO {
  arCurrencyId: number;
  currCode?: string;
  currencyName?: string;
  isDefault?: boolean;
  rowState?: 'Normal' | 'Add' | 'Edit' | 'Delete';
}

export interface QoArDeliveryDTO {
  arDeliveryId: number;
  contactName?: string;
  isDefault?: boolean;
  addNumber?: string; addMoo?: string; addBuilding?: string;
  addSoi?: string; addRoad?: string; addTumbon?: string;
  addAmphur?: string; provinceCode?: string; postalCode?: string;
  countryCode?: string; address?: string; phoneNo?: string; faxNo?: string;
  portOfDischarge?: string; portOfDestination?: string;
  rowState?: 'Normal' | 'Add' | 'Edit' | 'Delete';
}

export interface QoArInvoiceAddrDTO {
  arInvoiceAddrId: number;
  contactName?: string;
  isDefault?: boolean;
  addNumber?: string; addMoo?: string; addBuilding?: string;
  addSoi?: string; addRoad?: string; addTumbon?: string;
  addAmphur?: string; provinceCode?: string; postalCode?: string;
  countryCode?: string; address?: string; phoneNo?: string; faxNo?: string;
  rowState?: 'Normal' | 'Add' | 'Edit' | 'Delete';
}

export interface QoArMasterData {
  ddlBillingMethod: { value: string; text: string }[];
  ddlSaleType: { value: string; text: string }[];
  ddlSalesGroup: { value: string; text: string }[];
  ddlZone: { value: string; text: string }[];
  ddlVatType: { value: string; text: string }[];
  ddlCountryFlag: { value: string; text: string }[];
}
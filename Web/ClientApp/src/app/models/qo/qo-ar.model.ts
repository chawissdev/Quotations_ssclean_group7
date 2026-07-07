// Angular/models/qo/qo-ar.model.ts
// TypeScript models สำหรับ QORT03/04

import { RowState } from '@app/shared/types/data.types';

export type ArStatus = 'N' | 'S' | 'W' | 'A' | 'R';

export interface QoArListDTO {
  arMasterId: string;
  arCode: string;
  arNameTha?: string;
  arNameEng?: string;
  arName?: string; // ชื่อลูกค้าตามภาษาที่เลือก (backend เลือกให้แล้ว) — ใช้แสดงในตาราง list
  salesId?: string;
  salesName?: string;
  headSalesId?: string;
  headSalesName?: string;
  salesGroup?: string;
  salesGroupName?: string;
  zoneCode?: string;
  zoneName?: string;
  empId?: string;
  empName?: string;
  billing?: string;
  billingName?: string;
  billingMethod?: string;
  arStatus?: ArStatus;
  salesApprovedDate?: string;
  active?: boolean;
  soMaintypeName?: string;
  refDoctype?: string;
  personalType?: string;
  taxId?: string;
  idCard?: string;
  phoneNo?: string;
}

export interface QoArDetailDTO {
  arMasterId: string;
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
  personalType?: string;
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
  soMaintypeId?: string;
  soSubtypeId?: string;
  headSalesId?: string;
  salesId?: string;
  incoterms?: string;
  incotermsRemark?: string;
  logtypeCode?: string;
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
  arContactId: string;
  contactName?: string;
  position?: string;
  phoneNo?: string;
  email?: string;
  isDefault?: boolean;
  contactFlag?: number;
  rowState?: RowState;
}

export interface QoArCurrencyDTO {
  arCurrencyId: string;
  currCode?: string;
  currencyName?: string;
  isDefault?: boolean;
  rowState?: RowState;
}

export interface QoArDeliveryDTO {
  arDeliveryId: string;
  contactName?: string;
  isDefault?: boolean;
  addNumber?: string; addMoo?: string; addBuilding?: string;
  addSoi?: string; addRoad?: string; addTumbon?: string;
  addAmphur?: string; provinceCode?: string; postalCode?: string;
  countryCode?: string; address?: string; phoneNo?: string; faxNo?: string;
  dischargePort?: string; destinationPort?: string;
  rowState?: RowState;
}

export interface QoArInvoiceAddrDTO {
  arInvoiceAddrId: string;
  contactName?: string;
  isDefault?: boolean;
  addNumber?: string; addMoo?: string; addBuilding?: string;
  addSoi?: string; addRoad?: string; addTumbon?: string;
  addAmphur?: string; provinceCode?: string; postalCode?: string;
  countryCode?: string; address?: string; phoneNo?: string; faxNo?: string;
  rowState?: RowState;
}

export interface QoArMasterData {
  ddlBillingMethod: { value: string; text: string }[];
  ddlSaleType: { value: string; text: string }[];
  ddlSubType: { value: string; text: string }[];
  ddlSalesGroup: { value: string; text: string }[];
  ddlZone: { value: string; text: string }[];
  ddlVatType: { value: string; text: string }[];
  ddlCountryFlag: { value: string; text: string }[];
  ddlCurrency: { value: string; label: string }[];
  ddlIncoterms: { value: string; text: string }[];
  ddlLogisticType: { value: string; text: string }[];
  ddlCreditTerm: { value: string; text: string }[];
  ddlReceiveType: { value: string; text: string }[];
  ddlArGroup: { value: string; text: string }[];
  ddlArType: { value: string; text: string }[];
  ddlPrefix: { value: string; text: string }[];
  hasReview: boolean;
}

export interface Qodt01ListQuery {
  soSubtypeId?: number;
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
  soSubtypeId?: number;
  paymentCode?: string;
  salesId?: string;
  arStatus?: string;
  arStatusName?: string;
  countryFlag?: string;
  isRevision?: boolean;
}

export interface QoQodt01DetailDTO {
  arMasterId: string;
  arCode: string;
  arNameTha?: string;
  soSubtypeId?: number;
  paymentCode?: string;
  salesId?: string;
  arStatus?: string;
  arStatusName?: string;
  countryFlag?: string;
}

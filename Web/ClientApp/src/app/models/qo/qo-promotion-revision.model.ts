// models/qo/qo-promotion-revision.model.ts
// เพิ่มเติมสำหรับ QORT11

import { QoProMasterDetailDTO, QoProArDTO, QoProCondDTO, QoProDetailDTO, RowState } from './qo-promotion.model';

// flag การแก้ไข
export enum RevisionFlag {
  Keep = 'N',    // คงเดิม
  Edit = 'E',    // ปรับราคา
  Delete = 'D',  // ยกเลิก
  Add = 'A',     // เพิ่มใหม่
}

export interface QoProArRevisionDTO extends QoProArDTO {
  revisionFlag: RevisionFlag;
}

export interface QoProCondRevisionDTO extends QoProCondDTO {
  revisionFlag: RevisionFlag;
}

export interface QoProDetailRevisionDTO extends QoProDetailDTO {
  revisionFlag: RevisionFlag;
  exwPrice?: number;  // ราคาโปรโมชันใหม่ (สำหรับ E)
}

export interface QoProMasterRevisionDTO extends Omit<QoProMasterDetailDTO, 'customers' | 'conditions' | 'details'> {
  remark?: string;
  customers: QoProArRevisionDTO[];
  conditions: QoProCondRevisionDTO[];
  details: QoProDetailRevisionDTO[];
}

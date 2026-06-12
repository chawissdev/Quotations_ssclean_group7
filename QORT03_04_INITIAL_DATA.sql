-- ============================================================
-- QORT03 / QORT04 — บันทึก/อนุมัติทะเบียนลูกค้า
-- ============================================================
-- รันไฟล์นี้หลังจาก INITIAL_DATA.sql ทำงานเสร็จแล้ว
-- TODO: แทนที่ "Back-End-Team" schema ด้วยชื่อ schema จริง
-- ============================================================

-- ------------------------------------------------------------
-- 1. CREATE TABLES
-- ------------------------------------------------------------

CREATE TABLE IF NOT EXISTS public.qo_ar_master (
    ar_master_id    bigserial           PRIMARY KEY,
    ou_code         varchar(20)         NOT NULL,
    ar_code         varchar(20)         NOT NULL,
    prefix_code     varchar(10),
    ar_name_tha     varchar(200),
    ar_name_eng     varchar(200),
    short_name      varchar(100),
    arstatus        varchar(2)          NOT NULL DEFAULT 'N',  -- N/S/W/A/R
    ar_type         varchar(2),
    main_ar_code    varchar(20),
    group_code      varchar(20),
    country_flag    varchar(2),         -- D=ในประเทศ, F=ต่างประเทศ
    type_code       varchar(20),
    receive_type_code varchar(20),
    effective       timestamptz,
    ref_doctype     varchar(20),
    tax_id          varchar(30),
    id_card         varchar(20),
    register_limit  numeric(18,2),
    address         varchar(500),
    add_number      varchar(50),
    add_moo         varchar(20),
    add_building    varchar(100),
    add_soi         varchar(100),
    add_road        varchar(100),
    add_tumbon      varchar(100),
    add_amphur      varchar(100),
    province_code   varchar(20),
    postal_code     varchar(10),
    country_code    varchar(10),
    phone_no        varchar(50),
    fax_no          varchar(50),
    web_site        varchar(200),
    facebook        varchar(200),
    lineid          varchar(100),
    vat_type        varchar(2),         -- I/E/N
    vat_rate        numeric(5,2),
    zone_code       varchar(20),
    zone_group_code varchar(20),
    sales_group     varchar(20),
    so_maintype_id  numeric(10),
    so_subtype_id   numeric(10),
    head_sales_id   varchar(20),
    sales_id        varchar(20),
    sales_type      varchar(20),
    incoterms       varchar(20),
    incoterms_remark varchar(200),
    logtype_code    varchar(20),
    stdpricelist    varchar(20),
    payment_code    varchar(20),
    credit_code     varchar(20),
    credit_limit    numeric(18,2),
    billing_method  varchar(10),
    billing         varchar(20),
    billing_ou_code varchar(20),
    emp_id          varchar(20),
    sales_prepared_by   varchar(100),
    sales_prepared_date timestamptz,
    sales_approved_by   varchar(100),
    sales_approved_date timestamptz,
    sales_reject_by     varchar(100),
    sales_reject_date   timestamptz,
    reject_reason       varchar(200),
    reject_remark       varchar(500),
    ar_remark       varchar(500),
    active          boolean             NOT NULL DEFAULT true,
    -- audit columns
    created_by      varchar(100),
    created_date    timestamptz,
    created_program varchar(100),
    updated_by      varchar(100),
    updated_date    timestamptz,
    updated_program varchar(100),
    UNIQUE (ou_code, ar_code)
);

CREATE TABLE IF NOT EXISTS public.qo_ar_contact (
    ar_contact_id   bigserial           PRIMARY KEY,
    ar_master_id    bigint              NOT NULL REFERENCES public.qo_ar_master(ar_master_id),
    ou_code         varchar(20)         NOT NULL,
    contact_name    varchar(200),
    position        varchar(100),
    phone_no        varchar(50),
    email           varchar(200),
    birth_date      timestamptz,
    gender          varchar(2),
    religion        varchar(50),
    is_default      boolean             DEFAULT false,
    contact_flag    int,                -- 1=ผู้ติดต่อ, 2=ผู้ติดต่อฉุกเฉิน
    created_by      varchar(100),
    created_date    timestamptz,
    created_program varchar(100),
    updated_by      varchar(100),
    updated_date    timestamptz,
    updated_program varchar(100)
);

CREATE TABLE IF NOT EXISTS public.qo_ar_currency (
    ar_currency_id  bigserial           PRIMARY KEY,
    ar_master_id    bigint              NOT NULL REFERENCES public.qo_ar_master(ar_master_id),
    ou_code         varchar(20)         NOT NULL,
    curr_code       varchar(10),
    is_default      boolean             DEFAULT false,
    created_by      varchar(100),
    created_date    timestamptz,
    created_program varchar(100),
    updated_by      varchar(100),
    updated_date    timestamptz,
    updated_program varchar(100)
);

CREATE TABLE IF NOT EXISTS public.qo_ar_delivery (
    ar_delivery_id  bigserial           PRIMARY KEY,
    ar_master_id    bigint              NOT NULL REFERENCES public.qo_ar_master(ar_master_id),
    ou_code         varchar(20)         NOT NULL,
    contact_name    varchar(200),
    is_default      boolean             DEFAULT false,
    add_number      varchar(50),
    add_moo         varchar(20),
    add_building    varchar(100),
    add_soi         varchar(100),
    add_road        varchar(100),
    add_tumbon      varchar(100),
    add_amphur      varchar(100),
    province_code   varchar(20),
    postal_code     varchar(10),
    country_code    varchar(10),
    address         varchar(500),
    phone_no        varchar(50),
    fax_no          varchar(50),
    port_of_discharge    varchar(100),
    port_of_destination  varchar(100),
    created_by      varchar(100),
    created_date    timestamptz,
    created_program varchar(100),
    updated_by      varchar(100),
    updated_date    timestamptz,
    updated_program varchar(100)
);

CREATE TABLE IF NOT EXISTS public.qo_ar_invoice_addr (
    ar_invoice_addr_id  bigserial       PRIMARY KEY,
    ar_master_id        bigint          NOT NULL REFERENCES public.qo_ar_master(ar_master_id),
    ou_code             varchar(20)     NOT NULL,
    contact_name        varchar(200),
    is_default          boolean         DEFAULT false,
    add_number          varchar(50),
    add_moo             varchar(20),
    add_building        varchar(100),
    add_soi             varchar(100),
    add_road            varchar(100),
    add_tumbon          varchar(100),
    add_amphur          varchar(100),
    province_code       varchar(20),
    postal_code         varchar(10),
    country_code        varchar(10),
    address             varchar(500),
    phone_no            varchar(50),
    fax_no              varchar(50),
    created_by          varchar(100),
    created_date        timestamptz,
    created_program     varchar(100),
    updated_by          varchar(100),
    updated_date        timestamptz,
    updated_program     varchar(100)
);

-- ------------------------------------------------------------
-- 2. PARAMETER — QO_AR_MASTER_REVIEW
-- ค่า Y = มี Flow ตรวจสอบก่อนอนุมัติ (status N → S → W → A)
-- ค่า N = ไม่มี Flow ตรวจสอบ        (status N → W → A)
-- ------------------------------------------------------------

INSERT INTO su.parameter (parameter_group_code, parameter_code, parameter_value, remark, created_by, created_date, created_program, updated_by, updated_date, updated_program)
VALUES ('QO', 'QO_AR_MASTER_REVIEW', 'N', 'Flag สำหรับเช็คเข้า Flow ตรวจสอบทะเบียนลูกค้า (Y = มี Flow ตรวจสอบ, N = ไม่มี)', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03')
ON CONFLICT (parameter_group_code, parameter_code) DO NOTHING;

-- ------------------------------------------------------------
-- 2.5 PROGRAM — QORT03 / QORT04
-- ------------------------------------------------------------

INSERT INTO su.program (program_code, program_name, program_path, system_code, module_code, created_by, created_date, created_program, updated_by, updated_date, updated_program)
VALUES
    ('QORT03', 'บันทึกทะเบียนลูกค้า',  '/qo/qort03', 'QO', 'qo', 'script', current_timestamp, 'script', 'script', current_timestamp, 'script'),
    ('QORT04', 'อนุมัติทะเบียนลูกค้า', '/qo/qort04', 'QO', 'qo', 'script', current_timestamp, 'script', 'script', current_timestamp, 'script')
ON CONFLICT (program_code) DO NOTHING;

-- ------------------------------------------------------------
-- 3. PROGRAM_LABEL — QORT03 (TH / EN)
-- module_code = 'qo' (lowercase) ตามที่ LazyTranslationService ใช้
-- ------------------------------------------------------------

-- QORT03 TH
INSERT INTO su.program_label (program_code, field_name, language_code, label_name, module_code, created_by, created_date, created_program, updated_by, updated_date, updated_program) VALUES
('QORT03', 'ProgramName',    'TH', 'บันทึกทะเบียนลูกค้า',    'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'ArCode',         'TH', 'รหัสลูกค้า',              'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'ArNameTha',      'TH', 'ชื่อลูกค้า (ไทย)',        'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'ArNameEng',      'TH', 'ชื่อลูกค้า (อังกฤษ)',    'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'SalesName',      'TH', 'พนักงานขาย',              'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'BillingMethod',  'TH', 'ประเภทการวางบิล',         'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'ArStatus',       'TH', 'สถานะ',                   'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'CountryFlag',    'TH', 'สถานที่ตั้ง',             'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'CustomerInfo',   'TH', 'ข้อมูลลูกค้า',           'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Address',        'TH', 'ที่อยู่',                 'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'AddNumber',      'TH', 'เลขที่',                  'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'AddMoo',         'TH', 'หมู่',                    'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'AddBuilding',    'TH', 'อาคาร',                   'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'AddSoi',         'TH', 'ซอย/ตรอก',               'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'AddRoad',        'TH', 'ถนน',                     'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'AddTumbon',      'TH', 'แขวง/ตำบล',              'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'AddAmphur',      'TH', 'เขต/อำเภอ',              'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'PostalCode',     'TH', 'ไปรษณีย์',               'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'PhoneNo',        'TH', 'โทรศัพท์',               'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'FaxNo',          'TH', 'โทรสาร',                  'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'TaxId',          'TH', 'เลขประจำตัวผู้เสียภาษี', 'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'VatType',        'TH', 'เงื่อนไขราคาขาย',        'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Zone',           'TH', 'เขตการขาย',              'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Remark',         'TH', 'หมายเหตุ',               'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Contacts',       'TH', 'ผู้ติดต่อ',              'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'ContactName',    'TH', 'ชื่อผู้ติดต่อ',          'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Position',       'TH', 'ตำแหน่ง',               'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Email',          'TH', 'อีเมล',                  'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Currencies',     'TH', 'สกุลเงิน',              'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Currency',       'TH', 'สกุลเงิน',              'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Deliveries',     'TH', 'ที่อยู่จัดส่ง',          'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Submit',         'TH', 'ยืนยัน',                 'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03')
ON CONFLICT DO NOTHING;

-- QORT03 EN
INSERT INTO su.program_label (program_code, field_name, language_code, label_name, module_code, created_by, created_date, created_program, updated_by, updated_date, updated_program) VALUES
('QORT03', 'ProgramName',    'EN', 'Customer Registration',   'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'ArCode',         'EN', 'Customer Code',           'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'ArNameTha',      'EN', 'Customer Name (TH)',      'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'ArNameEng',      'EN', 'Customer Name (EN)',      'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'SalesName',      'EN', 'Salesperson',             'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'BillingMethod',  'EN', 'Billing Method',          'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'ArStatus',       'EN', 'Status',                  'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'CountryFlag',    'EN', 'Location',                'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'CustomerInfo',   'EN', 'Customer Information',    'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Address',        'EN', 'Address',                 'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'AddNumber',      'EN', 'No.',                     'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'AddMoo',         'EN', 'Moo',                     'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'AddBuilding',    'EN', 'Building',                'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'AddSoi',         'EN', 'Soi',                     'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'AddRoad',        'EN', 'Road',                    'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'AddTumbon',      'EN', 'Sub-district',            'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'AddAmphur',      'EN', 'District',                'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'PostalCode',     'EN', 'Postal Code',             'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'PhoneNo',        'EN', 'Phone',                   'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'FaxNo',          'EN', 'Fax',                     'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'TaxId',          'EN', 'Tax ID',                  'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'VatType',        'EN', 'VAT Type',                'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Zone',           'EN', 'Sales Zone',              'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Remark',         'EN', 'Remark',                  'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Contacts',       'EN', 'Contacts',                'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'ContactName',    'EN', 'Contact Name',            'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Position',       'EN', 'Position',                'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Email',          'EN', 'Email',                   'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Currencies',     'EN', 'Currencies',              'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Currency',       'EN', 'Currency',                'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Deliveries',     'EN', 'Delivery Addresses',      'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03'),
('QORT03', 'Submit',         'EN', 'Submit',                  'qo', 'script', current_timestamp, 'QORT03', 'script', current_timestamp, 'QORT03')
ON CONFLICT DO NOTHING;

-- ------------------------------------------------------------
-- QORT04 TH / EN
-- ------------------------------------------------------------

INSERT INTO su.program_label (program_code, field_name, language_code, label_name, module_code, created_by, created_date, created_program, updated_by, updated_date, updated_program) VALUES
('QORT04', 'ProgramName',       'TH', 'อนุมัติทะเบียนลูกค้า',        'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'ArCode',            'TH', 'รหัสลูกค้า',                  'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'ArNameTha',         'TH', 'ชื่อลูกค้า',                  'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'SalesName',         'TH', 'พนักงานขาย',                  'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'ArStatus',          'TH', 'สถานะ',                       'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'ApprovedDate',      'TH', 'วันที่อนุมัติ',               'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'Status',            'TH', 'สถานะ',                       'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'ApproveSelected',   'TH', 'อนุมัติรายการที่เลือก',       'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'Approve',           'TH', 'อนุมัติ',                     'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'Reject',            'TH', 'ส่งกลับ',                     'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04')
ON CONFLICT DO NOTHING;

INSERT INTO su.program_label (program_code, field_name, language_code, label_name, module_code, created_by, created_date, created_program, updated_by, updated_date, updated_program) VALUES
('QORT04', 'ProgramName',       'EN', 'Customer Approval',            'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'ArCode',            'EN', 'Customer Code',                'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'ArNameTha',         'EN', 'Customer Name',                'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'SalesName',         'EN', 'Salesperson',                  'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'ArStatus',          'EN', 'Status',                       'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'ApprovedDate',      'EN', 'Approved Date',                'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'Status',            'EN', 'Status',                       'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'ApproveSelected',   'EN', 'Approve Selected',             'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'Approve',           'EN', 'Approve',                      'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04'),
('QORT04', 'Reject',            'EN', 'Return',                       'qo', 'script', current_timestamp, 'QORT04', 'script', current_timestamp, 'QORT04')
ON CONFLICT DO NOTHING;

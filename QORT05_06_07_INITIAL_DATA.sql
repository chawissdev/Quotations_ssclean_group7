-- =====================================================
-- QORT05, QORT06, QORT07 — Schema & Initial Data
-- =====================================================

-- Table: qo_price_master
CREATE TABLE IF NOT EXISTS qo_price_master (
    pl_id           BIGSERIAL PRIMARY KEY,
    ou_code         VARCHAR(10) NOT NULL,
    pl_code         VARCHAR(20) NOT NULL,
    pl_name_tha     VARCHAR(200),
    pl_name_eng     VARCHAR(200),
    pl_type         CHAR(1),          -- S=Standard, N=Specific
    std_type        CHAR(1),          -- 1=Standard, N=Specific
    curr_code       VARCHAR(10),
    vat_type        CHAR(1) DEFAULT 'E',  -- E=Exclude, I=Include
    start_date      TIMESTAMPTZ,
    end_date        TIMESTAMPTZ,
    rev_no          INT NOT NULL DEFAULT 0,
    rev_date        TIMESTAMPTZ,
    is_max_rev      BOOLEAN NOT NULL DEFAULT TRUE,
    customer_cond   CHAR(1) DEFAULT '0',  -- 0=All, 1=Specific, 2=Exclude
    status          CHAR(1) DEFAULT 'N',  -- N/W/A/C/R
    remark          TEXT,
    note            TEXT,
    confirm_by      VARCHAR(100),
    confirm_date    TIMESTAMPTZ,
    created_by      VARCHAR(100),
    created_date    TIMESTAMP,
    created_program VARCHAR(100),
    updated_by      VARCHAR(100),
    updated_date    TIMESTAMP,
    updated_program VARCHAR(100),
    CONSTRAINT uq_price_master UNIQUE (ou_code, pl_code, rev_no)
);

-- Table: qo_price_detail
CREATE TABLE IF NOT EXISTS qo_price_detail (
    pl_detail_id    BIGSERIAL PRIMARY KEY,
    pl_id           BIGINT NOT NULL REFERENCES qo_price_master(pl_id),
    ou_code         VARCHAR(10),
    item_id         BIGINT NOT NULL,
    product_type    CHAR(1),         -- F=Goods, S=Service
    ratio_setup_id  BIGINT NOT NULL,
    exfac_price     NUMERIC(18,4),
    start_date      TIMESTAMPTZ,
    end_date        TIMESTAMPTZ,
    main_pack       CHAR(1) DEFAULT 'Y',
    line_status     CHAR(1) DEFAULT 'N',
    revision_flag   CHAR(1) DEFAULT 'N',  -- N=คงเดิม, E=ปรับราคา, D=ยกเลิก, A=เพิ่ม
    approve_by      VARCHAR(100),
    approve_date    TIMESTAMPTZ,
    created_by      VARCHAR(100),
    created_date    TIMESTAMP,
    created_program VARCHAR(100),
    updated_by      VARCHAR(100),
    updated_date    TIMESTAMP,
    updated_program VARCHAR(100)
);

-- Table: qo_price_ar
CREATE TABLE IF NOT EXISTS qo_price_ar (
    pl_ar_id        BIGSERIAL PRIMARY KEY,
    pl_id           BIGINT NOT NULL REFERENCES qo_price_master(pl_id),
    ou_code         VARCHAR(10),
    ar_code         VARCHAR(20),
    revision_flag   CHAR(1) DEFAULT 'N',  -- N=คงเดิม, A=เพิ่ม, D=ยกเลิก
    created_by      VARCHAR(100),
    created_date    TIMESTAMP,
    created_program VARCHAR(100),
    updated_by      VARCHAR(100),
    updated_date    TIMESTAMP,
    updated_program VARCHAR(100)
);

-- Table: qo_setup (if not exists)
CREATE TABLE IF NOT EXISTS qo_setup (
    data_id             SERIAL PRIMARY KEY,
    ou_code             VARCHAR(10) NOT NULL,
    pl_type             CHAR(1) NOT NULL,
    active              BOOLEAN NOT NULL DEFAULT TRUE,
    qo_setup_name_tha   VARCHAR(200),
    qo_setup_name_eng   VARCHAR(200),
    running_no          VARCHAR(20),
    digit               NUMERIC(2),
    created_by          VARCHAR(100),
    created_date        TIMESTAMP,
    created_program     VARCHAR(100),
    updated_by          VARCHAR(100),
    updated_date        TIMESTAMP,
    updated_program     VARCHAR(100),
    CONSTRAINT uq_qo_setup UNIQUE (ou_code, pl_type)
);

-- Seed: qo_setup for Standard Price and Specific Price
INSERT INTO qo_setup (ou_code, pl_type, active, qo_setup_name_tha, qo_setup_name_eng, running_no, digit)
VALUES
    ('1001', 'S', TRUE, 'Standard Price', 'Standard Price', 'PL', 5),
    ('1001', 'N', TRUE, 'Specific Price', 'Specific Price', 'PL', 5)
ON CONFLICT (ou_code, pl_type) DO NOTHING;

-- Indexes for performance
CREATE INDEX IF NOT EXISTS idx_price_master_oucode_status ON qo_price_master (ou_code, status);
CREATE INDEX IF NOT EXISTS idx_price_master_plcode ON qo_price_master (ou_code, pl_code);
CREATE INDEX IF NOT EXISTS idx_price_detail_plid ON qo_price_detail (pl_id);
CREATE INDEX IF NOT EXISTS idx_price_ar_plid ON qo_price_ar (pl_id);

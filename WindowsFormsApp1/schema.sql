DROP DATABASE IF EXISTS vaultify;
CREATE DATABASE vaultify;
USE vaultify;


-- =========================================
-- EMPLOYEES & ROLES
-- Roles:
--   SYSADMIN   : Full system access, account management, role assignment, tax brackets
--   SUPERVISOR : Manages collector assignments to tax brackets
--   COLLECTOR  : Processes collection documents assigned by Admin/Supervisor
--   ASSESSOR   : Reviews property records, valuations, and property tax assessments
-- =========================================

CREATE TABLE employees (
    employee_id INT AUTO_INCREMENT PRIMARY KEY,
    full_name VARCHAR(150) NOT NULL,
    official_title VARCHAR(100) NULL,
    username VARCHAR(100) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    fingerprint_template BLOB NULL,
    role ENUM('SYSADMIN', 'SUPERVISOR', 'COLLECTOR', 'ASSESSOR') NOT NULL DEFAULT 'COLLECTOR',
    status ENUM('ACTIVE', 'INACTIVE') NOT NULL DEFAULT 'ACTIVE',
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
        ON UPDATE CURRENT_TIMESTAMP
);

-- =========================================
-- TAX BRACKETS / DOCUMENT CATEGORIES
-- Represents the collection windows/documents (General Collections, RPT Form 5-A, etc.)
-- =========================================

CREATE TABLE tax_brackets (
    bracket_id INT AUTO_INCREMENT PRIMARY KEY,
    code VARCHAR(50) NOT NULL UNIQUE,
    name VARCHAR(150) NOT NULL,
    description TEXT,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

INSERT INTO tax_brackets (code, name, description) VALUES
('GEN_COLLECTION', 'General Collection & Miscellaneous Fees', 'Mayors Permit, Sanitation, Market Stall, Building Permit, Tricycle, Traffic Violations, etc.'),
('RPT_FORM_5A', 'Real Property Tax (Form 5-A)', 'Basic Real Property Tax & Special Education Fund (SEF) Collections / Amilyar'),
('BUSINESS_TAX', 'Business Taxes & Licenses', 'Municipal business tax assessments, renewals, and regulatory penalties');

-- =========================================
-- COLLECTOR ASSIGNMENTS
-- Managed by SysAdmins and Supervisors to assign Collectors to Tax Brackets
-- =========================================

CREATE TABLE collector_assignments (
    assignment_id INT AUTO_INCREMENT PRIMARY KEY,
    employee_id INT NOT NULL,
    bracket_id INT NOT NULL,
    assigned_by INT NOT NULL,
    assigned_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (employee_id) REFERENCES employees(employee_id) ON DELETE CASCADE,
    FOREIGN KEY (bracket_id) REFERENCES tax_brackets(bracket_id) ON DELETE CASCADE,
    FOREIGN KEY (assigned_by) REFERENCES employees(employee_id),
    UNIQUE (employee_id, bracket_id)
);

-- =========================================
-- TAXPAYERS
-- =========================================

CREATE TABLE taxpayers (
    taxpayer_id INT AUTO_INCREMENT PRIMARY KEY,
    taxpayer_number VARCHAR(50) NOT NULL UNIQUE,
    full_name VARCHAR(200) NOT NULL,
    taxpayer_type ENUM('INDIVIDUAL', 'BUSINESS', 'GOVERNMENT') NOT NULL DEFAULT 'INDIVIDUAL',
    first_name VARCHAR(100) NULL,
    last_name VARCHAR(100) NULL,
    business_name VARCHAR(200) NULL,
    address VARCHAR(255) NOT NULL,
    barangay VARCHAR(100) NOT NULL DEFAULT '',
    date_of_birth DATE NULL,
    sex ENUM('Male', 'Female', 'Prefer not to say') NULL,
    contact_number VARCHAR(30) NULL,
    email VARCHAR(150) NULL,
    date_registered DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    status ENUM('ACTIVE', 'INACTIVE') NOT NULL DEFAULT 'ACTIVE',
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
        ON UPDATE CURRENT_TIMESTAMP
);

-- =========================================
-- TAX RECORDS
-- =========================================

CREATE TABLE tax_records (
    tax_record_id INT AUTO_INCREMENT PRIMARY KEY,
    taxpayer_id INT NOT NULL,
    bracket_id INT NULL,
    tax_type VARCHAR(100) NOT NULL,
    tax_period VARCHAR(50) NOT NULL,
    amount_due DECIMAL(12,2) NOT NULL,
    due_date DATE,
    status ENUM('UNPAID', 'PARTIAL', 'PAID', 'OVERDUE') NOT NULL DEFAULT 'UNPAID',
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
        ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (taxpayer_id) REFERENCES taxpayers(taxpayer_id),
    FOREIGN KEY (bracket_id) REFERENCES tax_brackets(bracket_id)
);

-- =========================================
-- LOCAL / GENERAL FUND CATEGORIES
-- Single source of truth for Local / General Fund tax & fee categories
-- =========================================

CREATE TABLE general_fund_categories (
    category_id INT AUTO_INCREMENT PRIMARY KEY,
    name VARCHAR(150) NOT NULL UNIQUE,
    display_order INT NOT NULL DEFAULT 0,
    is_active TINYINT(1) NOT NULL DEFAULT 1,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

INSERT INTO general_fund_categories (name, display_order) VALUES
('TAGPUAN SA SUBIC AY'' REGISTRATION FEE', 1),
('LCR', 2),
('MAYORS CLEARANCE', 3),
('SECRETARIES FEE', 4),
('MARKET STALL FEE', 5),
('BUSINESS TAX', 6),
('BUSINESS PENALTY', 7),
('SANITATION FEE', 8),
('BUILDING PERMIT', 9),
('BUSINESS PLATE/ STICKER', 10),
('MAYORS PERMIT', 11),
('ZONING', 12),
('LOT RENTAL', 13),
('MAYORS WORKING PERMIT', 14),
('TRAFFIC VIOLATION', 15),
('TRICYCLE', 16),
('FISHING', 17),
('MED FEE', 18),
('PHIL. HEALTH INSURANCE CORP.', 19),
('PCSO', 20),
('PEDDLER', 21),
('GARBAGE FEE', 22),
('SOCIAL HYGIENE', 23);

-- =========================================
-- PAYMENTS / OFFICIAL RECEIPTS
-- =========================================

CREATE TABLE payments (
    payment_id INT AUTO_INCREMENT PRIMARY KEY,
    receipt_number VARCHAR(50) NOT NULL UNIQUE,
    tax_record_id INT NULL,
    bracket_id INT NULL,
    fee_category VARCHAR(150) NULL,
    processed_by INT NOT NULL,
    amount_paid DECIMAL(12,2) NOT NULL,
    payment_date DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    payment_method ENUM('CASH', 'CHECK', 'OTHER') NOT NULL DEFAULT 'CASH',
    remarks TEXT,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (tax_record_id) REFERENCES tax_records(tax_record_id),
    FOREIGN KEY (bracket_id) REFERENCES tax_brackets(bracket_id),
    FOREIGN KEY (processed_by) REFERENCES employees(employee_id)
);

-- =========================================
-- OFFICIAL RECEIPT (OR) BOOKLETS
-- =========================================

CREATE TABLE or_booklets (
    booklet_id INT AUTO_INCREMENT PRIMARY KEY,
    employee_id INT NOT NULL,
    series_prefix VARCHAR(20) NOT NULL DEFAULT '2026-',
    start_number INT NOT NULL,
    end_number INT NOT NULL,
    current_number INT NOT NULL,
    status ENUM('ACTIVE', 'EXHAUSTED', 'RETURNED') NOT NULL DEFAULT 'ACTIVE',
    assigned_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (employee_id) REFERENCES employees(employee_id) ON DELETE CASCADE
);

-- =========================================
-- PROPERTY ASSESSMENTS (Assessor Role)
-- =========================================

CREATE TABLE property_assessments (
    assessment_id INT AUTO_INCREMENT PRIMARY KEY,
    td_number VARCHAR(50) NOT NULL UNIQUE,
    taxpayer_id INT NULL,
    owner_name VARCHAR(150) NOT NULL,
    property_location VARCHAR(255) NOT NULL,
    property_class ENUM('Residential', 'Commercial', 'Agricultural', 'Industrial / other') NOT NULL DEFAULT 'Residential',
    assessed_value DECIMAL(14,2) NOT NULL,
    status ENUM('Reviewed', 'For review', 'Reassessment due') NOT NULL DEFAULT 'For review',
    assigned_assessor_id INT NULL,
    assessed_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
        ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (taxpayer_id) REFERENCES taxpayers(taxpayer_id),
    FOREIGN KEY (assigned_assessor_id) REFERENCES employees(employee_id)
);

-- =========================================
-- AUDIT LOGS
-- =========================================

CREATE TABLE audit_logs (
    log_id BIGINT AUTO_INCREMENT PRIMARY KEY,
    employee_id INT,
    action VARCHAR(50) NOT NULL,
    table_name VARCHAR(100),
    record_id INT,
    details TEXT,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (employee_id) REFERENCES employees(employee_id)
);
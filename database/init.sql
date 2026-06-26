-- 🗄️ database/init.sql - High-Performance Database Schema

-- 1. Clean teardown for local testing repeatability
DROP TABLE IF EXISTS order_audit_logs;
DROP TABLE IF EXISTS orders;
DROP TABLE IF EXISTS customers;

-- 2. Establish Primary Tables
CREATE TABLE customers (
    customer_id SERIAL PRIMARY KEY,
    first_name VARCHAR(50) NOT NULL,
    last_name VARCHAR(50) NOT NULL,
    email VARCHAR(100) UNIQUE NOT NULL,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE orders (
    order_id SERIAL PRIMARY KEY,
    customer_id INT NOT NULL,
    order_date TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    order_amount NUMERIC(12, 2) NOT NULL CHECK (order_amount >= 0),
    order_status VARCHAR(20) NOT NULL DEFAULT 'Pending',
    payment_method VARCHAR(30),
    CONSTRAINT fk_customer FOREIGN KEY (customer_id) REFERENCES customers(customer_id) ON DELETE RESTRICT
);

-- 3. Create high-performance transactional audit table
CREATE TABLE order_audit_logs (
    log_id SERIAL PRIMARY KEY,
    order_id INT NOT NULL,
    old_status VARCHAR(20),
    new_status VARCHAR(20),
    changed_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP
);

-- 4. PERFORMANCE TUNING: Indexing Strategy
-- SAA/DB Best Practice: Foreign keys do NOT automatically get indexed in PostgreSQL. 
-- Adding a composite B-Tree index heavily optimizes join queries and status-filtering lookups.
CREATE INDEX idx_orders_customer_id ON orders(customer_id);
CREATE INDEX idx_orders_status_date ON orders(order_status, order_date DESC);
CREATE INDEX idx_orders_customer_date ON orders(customer_id, order_date DESC);
CREATE INDEX idx_order_audit_logs_order_changed_at ON order_audit_logs(order_id, changed_at DESC);

-- 5. CONCURRENCY CONTROL: Advanced Database Trigger
-- This automated function instantly captures status changes inside the engine without forcing
-- the .NET application backend to make secondary, latency-heavy database calls.
CREATE OR REPLACE FUNCTION log_order_status_change()
RETURNS TRIGGER AS $$
BEGIN
    IF (OLD.order_status IS DISTINCT FROM NEW.order_status) THEN
        INSERT INTO order_audit_logs (order_id, old_status, new_status)
        VALUES (NEW.order_id, OLD.order_status, NEW.order_status);
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_on_order_status_change
    AFTER UPDATE ON orders
    FOR EACH ROW
    EXECUTE FUNCTION log_order_status_change();

-- 6. Seed initial verification data
INSERT INTO customers (first_name, last_name, email) VALUES
('Jane', 'Doe', 'jane.doe@enterprise.com'),
('Alex', 'Smith', 'alex.smith@cloudtech.org');

INSERT INTO orders (customer_id, order_amount, order_status, payment_method) VALUES
(1, 1250.50, 'Completed', 'Credit Card'),
(2, 450.00, 'Pending', 'AWS Marketplace');
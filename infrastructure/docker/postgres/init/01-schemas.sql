-- =============================================================================
-- Runs once on first container start (empty data directory).
-- Creates one schema per module group. See docs/database/schema.md.
-- No cross-schema foreign keys by design.
-- =============================================================================

CREATE EXTENSION IF NOT EXISTS postgis;
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
CREATE EXTENSION IF NOT EXISTS pgcrypto;
CREATE EXTENSION IF NOT EXISTS btree_gist;   -- needed for booking exclusion constraints

CREATE SCHEMA IF NOT EXISTS identity;
CREATE SCHEMA IF NOT EXISTS customer;
CREATE SCHEMA IF NOT EXISTS provider;
CREATE SCHEMA IF NOT EXISTS catalog;
CREATE SCHEMA IF NOT EXISTS geo;
CREATE SCHEMA IF NOT EXISTS booking;
CREATE SCHEMA IF NOT EXISTS finance;
CREATE SCHEMA IF NOT EXISTS trust;
CREATE SCHEMA IF NOT EXISTS ops;
CREATE SCHEMA IF NOT EXISTS audit;

COMMENT ON SCHEMA identity IS 'Accounts, roles, sessions';
COMMENT ON SCHEMA customer IS 'Customer profiles';
COMMENT ON SCHEMA provider IS 'Professional profiles, verification, availability';
COMMENT ON SCHEMA catalog IS 'Service categories, services, packages, prices';
COMMENT ON SCHEMA geo IS 'Addresses, localities, service areas (PostGIS)';
COMMENT ON SCHEMA booking IS 'Bookings, dispatch, tracking, quotations';
COMMENT ON SCHEMA finance IS 'Payments, refunds, ledger, earnings, payouts';
COMMENT ON SCHEMA trust IS 'Reviews, complaints';
COMMENT ON SCHEMA ops IS 'Notifications, settings, stored files, outbox';
COMMENT ON SCHEMA audit IS 'Append-only audit log';

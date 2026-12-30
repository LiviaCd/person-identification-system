-- Runs once, when the data volume is empty. The Dashboard database (pid_dashboard) is created by
-- POSTGRES_DB; every other service owns a database of its own.
CREATE DATABASE pid_recognition;
CREATE DATABASE pid_alerts;

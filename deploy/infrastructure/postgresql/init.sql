-- =============================================================================
-- AiService — PostgreSQL 初始化脚本 (Docker Compose 自动执行)
-- 路径: deploy/infrastructure/postgresql/init.sql
-- =============================================================================

CREATE USER aiservice WITH ENCRYPTED PASSWORD 'password_DnFDrc';



-- 创建业务数据库
SELECT 'CREATE DATABASE aiservice_identity'    WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'aiservice_identity');
SELECT 'CREATE DATABASE aiservice_teams'
    WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'aiservice_teams');
SELECT 'CREATE DATABASE aiservice_applications'
    WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'aiservice_applications');    
SELECT 'CREATE DATABASE aiservice_knowledgebase'
    WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'aiservice_knowledgebase');    
SELECT 'CREATE DATABASE aiservice_conversation'
    WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'aiservice_conversation');    
SELECT 'CREATE DATABASE aiservice_agents'
    WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'aiservice_agents');    

-- 授予权限
GRANT ALL PRIVILEGES ON DATABASE aiservice_identity TO aiservice;
GRANT ALL PRIVILEGES ON DATABASE aiservice_teams TO aiservice;
GRANT ALL PRIVILEGES ON DATABASE aiservice_applications TO aiservice;
GRANT ALL PRIVILEGES ON DATABASE aiservice_knowledgebase TO aiservice;
GRANT ALL PRIVILEGES ON DATABASE aiservice_conversation TO aiservice;
GRANT ALL PRIVILEGES ON DATABASE aiservice_agents TO aiservice;


-- 授予用户对 public schema 的所有权限
GRANT ALL ON SCHEMA public TO aiservice;

-- 授予用户对 public schema 中未来创建的表的所有权限
GRANT ALL PRIVILEGES ON ALL TABLES IN SCHEMA public TO aiservice;
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT ALL ON TABLES TO aiservice;


GRANT CREATE ON SCHEMA public TO aiservice;
/* =====================================================================
   Student Management System - CS312 (ADO.NET)
   Script 1 of 3: create the database
   Run this script while connected to the master database (SSMS).
   ===================================================================== */
IF DB_ID(N'StudentManagementSystemDb') IS NULL
    CREATE DATABASE [StudentManagementSystemDb];
GO

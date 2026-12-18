/* =====================================================================
   01 - TẠO DATABASE
   Hệ thống quản lý bán nội thất: Khách hàng | QuanTri | Nhân viên giao hàng | Nhân viên kho
   SQL Server 2016+ (dùng CREATE OR ALTER ở file 07, 08 -> cần 2016 SP1+)
   ===================================================================== */
USE master;
GO

IF DB_ID(N'QuanLyNoiThatDB') IS NULL
BEGIN
    CREATE DATABASE QuanLyNoiThatDB
    COLLATE Vietnamese_100_CI_AS;
END
GO

USE QuanLyNoiThatDB;
GO

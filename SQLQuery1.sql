create database SaaraMTrackDB;

use SaaraMTrackDB;

create table Groups (
	GroupId int identity Primary key,
	GroupName nvarchar(100) not null,
	IsActive bit default 1
);

create table Users (
	UserId int identity primary key,
	UserName varchar(100) not null,
	PasswordHash varchar(255) not null,
	GroupId int,
	Designation varchar(100),
	UserType varchar(20),
	isActive bit default 1,
	foreign key (GroupId) references groups(GroupId)
);

CREATE TABLE Areas (
    AreaId INT IDENTITY PRIMARY KEY,
    AreaName NVARCHAR(100) NOT NULL,
    IsActive BIT DEFAULT 1
);

CREATE TABLE ProductFamilies (
    ProductFamilyId INT IDENTITY PRIMARY KEY,
    ProductFamilyName NVARCHAR(100) NOT NULL,
    IsActive BIT DEFAULT 1
);


CREATE TABLE Products (
    ProductId INT IDENTITY PRIMARY KEY,
    ProductFamilyId INT,
    ProductName NVARCHAR(150) NOT NULL,
    Description NVARCHAR(255),
    DealerPriceBT DECIMAL(10,2),
    EndUserPriceBT DECIMAL(10,2),
    BoxPriceBT DECIMAL(10,2),
    IsActive BIT DEFAULT 1,
    FOREIGN KEY (ProductFamilyId) REFERENCES ProductFamilies(ProductFamilyId)
);


CREATE TABLE Leads (
    LeadId INT IDENTITY PRIMARY KEY,
    LeadName NVARCHAR(150) NOT NULL,
    AreaId INT,
    ProductId INT,
    LeadType NVARCHAR(50), -- General / Business
    StartDate DATE,
    BusinessName NVARCHAR(150),
    CompanyAddress NVARCHAR(255),
    ContactPerson NVARCHAR(100),
    MobileNumber NVARCHAR(15),
    EmailId NVARCHAR(100),
    LeadStatus NVARCHAR(50),
    CreatedBy INT,
    CreatedDate DATETIME DEFAULT GETDATE(),
    IsActive BIT DEFAULT 1,
    FOREIGN KEY (AreaId) REFERENCES Areas(AreaId),
    FOREIGN KEY (ProductId) REFERENCES Products(ProductId),
    FOREIGN KEY (CreatedBy) REFERENCES Users(UserId)
);


CREATE TABLE Activities (
    ActivityId INT IDENTITY PRIMARY KEY,
    LeadId INT,
    ActivityDate DATE,
    Details NVARCHAR(255),
    NextAction NVARCHAR(255),
    NextActionDate DATE,
    LeadStatus NVARCHAR(50),
    CreatedBy INT,
    CreatedDate DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (LeadId) REFERENCES Leads(LeadId),
    FOREIGN KEY (CreatedBy) REFERENCES Users(UserId)
);


CREATE TABLE ActivityUsers (
    ActivityUserId INT IDENTITY PRIMARY KEY,
    ActivityId INT,
    UserId INT,
    FOREIGN KEY (ActivityId) REFERENCES Activities(ActivityId),
    FOREIGN KEY (UserId) REFERENCES Users(UserId)
);


CREATE TABLE Transactions (
    TransactionId INT IDENTITY PRIMARY KEY,
    LeadId INT,
    ProductId INT,
    InvoiceNumber NVARCHAR(100),
    TransactionDate DATE,
    InvoiceAmountBT DECIMAL(10,2),
    InvoiceAmountAT DECIMAL(10,2),
    NetAmount DECIMAL(10,2),
    ProductSerialNumber NVARCHAR(100),
    PaidAmount DECIMAL(10,2),
    CreatedDate DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (LeadId) REFERENCES Leads(LeadId),
    FOREIGN KEY (ProductId) REFERENCES Products(ProductId)
);



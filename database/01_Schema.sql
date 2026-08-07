/* ============================================================
   Event & Parking Reservation System - Full Database Schema
   Target: SQL Server
   ============================================================ */

IF DB_ID('EventParkingSystem') IS NULL
    CREATE DATABASE EventParkingSystem;
GO
USE EventParkingSystem;
GO

/* ---------------- Customers ---------------- */
CREATE TABLE Customers (
    CustomerId              INT IDENTITY(1,1) PRIMARY KEY,
    FullName                NVARCHAR(150)   NOT NULL,
    Email                   NVARCHAR(200)   NOT NULL UNIQUE,
    PhoneNumber             NVARCHAR(20)    NULL,
    PasswordHash            NVARCHAR(300)   NOT NULL,
    Status                  NVARCHAR(20)    NOT NULL DEFAULT 'Active',      -- Active / Deactivated
    EmailVerified           BIT             NOT NULL DEFAULT 0,
    EmailVerificationToken       NVARCHAR(300) NULL,   -- hashed
    EmailVerificationTokenExpiresAt DATETIME2 NULL,
    PasswordResetToken            NVARCHAR(300) NULL,  -- hashed
    PasswordResetTokenExpiresAt   DATETIME2 NULL,
    Role                    NVARCHAR(20)    NOT NULL DEFAULT 'Customer',    -- Customer / Admin
    CreatedAt               DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt               DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

/* ---------------- Venues ---------------- */
CREATE TABLE Venues (
    VenueId       INT IDENTITY(1,1) PRIMARY KEY,
    Name          NVARCHAR(150)  NOT NULL,
    Address       NVARCHAR(300)  NOT NULL,
    Capacity      INT            NOT NULL,
    CreatedAt     DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt     DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

/* ---------------- EventCategories ---------------- */
CREATE TABLE EventCategories (
    CategoryId    INT IDENTITY(1,1) PRIMARY KEY,
    Name          NVARCHAR(100)  NOT NULL UNIQUE,
    CreatedAt     DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

/* ---------------- Events ---------------- */
CREATE TABLE Events (
    EventId       INT IDENTITY(1,1) PRIMARY KEY,
    Name          NVARCHAR(200)  NOT NULL,
    VenueId       INT            NOT NULL REFERENCES Venues(VenueId),
    CategoryId    INT            NOT NULL REFERENCES EventCategories(CategoryId),
    EventDate     DATE           NOT NULL,
    StartTime     TIME           NOT NULL,
    EndTime       TIME           NOT NULL,
    TicketPrice   DECIMAL(10,2)  NOT NULL,
    ParkingFee    DECIMAL(10,2)  NOT NULL DEFAULT 0,
    Capacity      INT            NOT NULL,               -- must not exceed Venue.Capacity
    CreatedAt     DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt     DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME()
);
GO
CREATE INDEX IX_Events_VenueId_Date ON Events(VenueId, EventDate);
GO

/* ---------------- Seats ---------------- */
CREATE TABLE Seats (
    SeatId        INT IDENTITY(1,1) PRIMARY KEY,
    EventId       INT            NOT NULL REFERENCES Events(EventId),
    RowLabel      NVARCHAR(10)   NOT NULL,
    SeatNumber    INT            NOT NULL,
    SeatCode      NVARCHAR(20)   NOT NULL,        -- e.g. A1, A2
    SeatType      NVARCHAR(30)   NOT NULL DEFAULT 'Standard',
    PriceOverride DECIMAL(10,2)  NULL,             -- optional tier price
    Status        NVARCHAR(20)   NOT NULL DEFAULT 'Available',  -- Available / Held / Booked
    CONSTRAINT UQ_Seats_Event_Code UNIQUE (EventId, SeatCode)
);
GO
CREATE INDEX IX_Seats_EventId_Status ON Seats(EventId, Status);
GO

/* ---------------- ParkingSlots ---------------- */
CREATE TABLE ParkingSlots (
    ParkingSlotId INT IDENTITY(1,1) PRIMARY KEY,
    EventId       INT            NOT NULL REFERENCES Events(EventId),
    Zone          NVARCHAR(20)   NULL,
    SlotNumber    NVARCHAR(20)   NOT NULL,
    Status        NVARCHAR(20)   NOT NULL DEFAULT 'Available', -- Available / Held / Reserved
    CONSTRAINT UQ_Parking_Event_Slot UNIQUE (EventId, SlotNumber)
);
GO
CREATE INDEX IX_ParkingSlots_EventId_Status ON ParkingSlots(EventId, Status);
GO

/* ---------------- Bookings ---------------- */
CREATE TABLE Bookings (
    BookingId       INT IDENTITY(1,1) PRIMARY KEY,
    BookingNumber   NVARCHAR(30)   NOT NULL UNIQUE,     -- e.g. BKG-2026-000123
    CustomerId      INT            NOT NULL REFERENCES Customers(CustomerId),
    EventId         INT            NOT NULL REFERENCES Events(EventId),
    Status          NVARCHAR(20)   NOT NULL DEFAULT 'Pending', -- Pending/Confirmed/Cancelled/Expired
    HoldExpiresAt   DATETIME2      NULL,
    TotalAmount     DECIMAL(10,2)  NOT NULL DEFAULT 0,
    CreatedAt       DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt       DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME()
);
GO
CREATE INDEX IX_Bookings_CustomerId ON Bookings(CustomerId);
CREATE INDEX IX_Bookings_Status_HoldExpiresAt ON Bookings(Status, HoldExpiresAt);
GO

/* ---------------- BookingSeats ---------------- */
CREATE TABLE BookingSeats (
    BookingSeatId INT IDENTITY(1,1) PRIMARY KEY,
    BookingId     INT NOT NULL REFERENCES Bookings(BookingId),
    SeatId        INT NOT NULL REFERENCES Seats(SeatId),
    PriceAtBooking DECIMAL(10,2) NOT NULL,
    CONSTRAINT UQ_BookingSeats UNIQUE (SeatId)   -- a seat can be attached to only one active booking row at a time
);
GO

/* ---------------- ParkingReservations ---------------- */
CREATE TABLE ParkingReservations (
    ParkingReservationId INT IDENTITY(1,1) PRIMARY KEY,
    BookingId       INT NOT NULL REFERENCES Bookings(BookingId),
    ParkingSlotId   INT NOT NULL REFERENCES ParkingSlots(ParkingSlotId),
    FeeAtReservation DECIMAL(10,2) NOT NULL,
    CONSTRAINT UQ_ParkingReservations_Slot UNIQUE (ParkingSlotId)
);
GO

/* ---------------- Payments ---------------- */
CREATE TABLE Payments (
    PaymentId     INT IDENTITY(1,1) PRIMARY KEY,
    BookingId     INT NOT NULL REFERENCES Bookings(BookingId),
    Amount        DECIMAL(10,2) NOT NULL,
    Status        NVARCHAR(20)  NOT NULL DEFAULT 'Completed',
    PaidAt        DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_Payments_Booking UNIQUE (BookingId)
);
GO

/* ---------------- Notifications ---------------- */
CREATE TABLE Notifications (
    NotificationId INT IDENTITY(1,1) PRIMARY KEY,
    CustomerId     INT NOT NULL REFERENCES Customers(CustomerId),
    Title          NVARCHAR(150) NOT NULL,
    Message        NVARCHAR(500) NOT NULL,
    Type           NVARCHAR(30)  NOT NULL,   -- Confirmation/Cancellation/Reminder/Update
    IsRead         BIT           NOT NULL DEFAULT 0,
    CreatedAt      DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);
GO
CREATE INDEX IX_Notifications_CustomerId_IsRead ON Notifications(CustomerId, IsRead);
GO

PRINT 'Schema created successfully.';

USE EventParkingSystem;
GO

/* To create the first admin account:
   1. Register normally through POST /api/customers/register (e.g. admin@eventparking.com).
   2. Verify the email using the link logged by ConsoleEmailService (see console output / logs).
   3. Promote that account to Admin with the statement below. BCrypt hashes are salted per-call,
      so we deliberately do not hardcode a password hash here — this keeps the seed script honest
      about how auth actually works instead of shipping a fake/unusable hash. */
-- UPDATE Customers SET Role = 'Admin' WHERE Email = 'admin@eventparking.com';
GO

IF NOT EXISTS (SELECT 1 FROM EventCategories WHERE Name = 'Concert')
BEGIN
    INSERT INTO EventCategories (Name) VALUES ('Concert'), ('Sports'), ('Conference'), ('Workshop');
END
GO

PRINT 'Seed data inserted.';


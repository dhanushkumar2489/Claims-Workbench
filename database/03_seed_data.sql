/*
    03_seed_data.sql
    Loads demo data: 12 claimants, 12 policies, 12 claims (2 per market across 6 markets),
    their status history (ClaimEvents) and a few communications.

    Run after 02_create_tables.sql:
        sqlcmd -S "(localdb)\MSSQLLocalDB" -d ClaimsWorkbench -i database\03_seed_data.sql

    Safe to re-run: existing data is deleted first, then everything is inserted again inside one transaction.

    Design notes
    - Dates are relative to the time the script runs (SYSUTCDATETIME), so "age" based dashboard rules
      such as "awaiting documents for more than 7 days" still produce results whenever you seed.
    - Every claim's event history follows the allowed transition map:
        Submitted -> UnderReview
        UnderReview -> AwaitingDocuments | Approved | Rejected
        AwaitingDocuments -> UnderReview
        Approved -> AwaitingRepair | Closed
        AwaitingRepair -> Closed
      Claims.Version = 1 + number of status changes, as it would be if the changes had gone through the API.
    - No ClaimDocuments rows are seeded, because their files would not exist in uploads/.
*/
USE ClaimsWorkbench;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;   -- any error rolls back the whole seed
GO

BEGIN TRANSACTION;

DECLARE @now DATETIME2(0) = SYSUTCDATETIME();

/* ---------------------------------------------------------------- clear existing data */
DELETE FROM dbo.Communications;
DELETE FROM dbo.ClaimDocuments;
DELETE FROM dbo.ClaimEvents;
DELETE FROM dbo.Claims;
DELETE FROM dbo.Policies;
DELETE FROM dbo.Claimants;

/* ---------------------------------------------------------------- Claimants */
SET IDENTITY_INSERT dbo.Claimants ON;
INSERT INTO dbo.Claimants (Id, FullName, Email, Phone, AddressLine, City, Country) VALUES
 ( 1, N'Oliver Bennett',    N'oliver.bennett@example.com',  N'+44 7700 900101', N'12 Station Road',        N'Leeds',      N'United Kingdom'),
 ( 2, N'Amelia Hughes',     N'amelia.hughes@example.com',   N'+44 7700 900102', N'4 Orchard Close',        N'Bristol',    N'United Kingdom'),
 ( 3, N'Cian Byrne',        N'cian.byrne@example.com',      N'+353 85 555 0103',N'7 Harbour View',         N'Cork',       N'Ireland'),
 ( 4, N'Aoife Walsh',       N'aoife.walsh@example.com',     N'+353 85 555 0104',N'22 Grand Canal St',      N'Dublin',     N'Ireland'),
 ( 5, N'Lukas Becker',      N'lukas.becker@example.com',    N'+49 151 5550105', N'Bahnhofstr. 18',         N'Cologne',    N'Germany'),
 ( 6, N'Hannah Schmidt',    N'hannah.schmidt@example.com',  N'+49 151 5550106', N'Lindenweg 3',            N'Munich',     N'Germany'),
 ( 7, N'Louis Martin',      N'louis.martin@example.com',    N'+33 6 55 50 01 07',N'15 Rue des Lilas',      N'Lyon',       N'France'),
 ( 8, N'Chloe Dubois',      N'chloe.dubois@example.com',    N'+33 6 55 50 01 08',N'3 Avenue Victor Hugo',  N'Bordeaux',   N'France'),
 ( 9, N'Javier Romero',     N'javier.romero@example.com',   N'+34 655 500 109', N'Calle Mayor 41',         N'Madrid',     N'Spain'),
 (10, N'Lucia Navarro',     N'lucia.navarro@example.com',   N'+34 655 500 110', N'Avinguda Diagonal 200',  N'Barcelona',  N'Spain'),
 (11, N'Daan de Vries',     N'daan.devries@example.com',    N'+31 6 5550 0111', N'Keizersgracht 90',       N'Amsterdam',  N'Netherlands'),
 (12, N'Sanne Jansen',      N'sanne.jansen@example.com',    N'+31 6 5550 0112', N'Oudegracht 12',          N'Utrecht',    N'Netherlands');
SET IDENTITY_INSERT dbo.Claimants OFF;

/* ---------------------------------------------------------------- Policies */
SET IDENTITY_INSERT dbo.Policies ON;
INSERT INTO dbo.Policies (Id, PolicyNumber, ClaimantId, Market, ProductType, Currency, CoverageLimit, Excess, StartDate, EndDate) VALUES
 ( 1, N'POL-UK-100001',  1, N'United Kingdom', N'Motor',    'GBP',  25000.00, 250.00, DATEADD(MONTH, -6, CAST(@now AS DATE)), DATEADD(MONTH, 6, CAST(@now AS DATE))),
 ( 2, N'POL-UK-100002',  2, N'United Kingdom', N'Property', 'GBP', 300000.00, 500.00, DATEADD(MONTH, -9, CAST(@now AS DATE)), DATEADD(MONTH, 3, CAST(@now AS DATE))),
 ( 3, N'POL-IE-200001',  3, N'Ireland',        N'Motor',    'EUR',  30000.00, 300.00, DATEADD(MONTH, -4, CAST(@now AS DATE)), DATEADD(MONTH, 8, CAST(@now AS DATE))),
 ( 4, N'POL-IE-200002',  4, N'Ireland',        N'Travel',   'EUR',   5000.00,  75.00, DATEADD(MONTH, -2, CAST(@now AS DATE)), DATEADD(MONTH,10, CAST(@now AS DATE))),
 ( 5, N'POL-DE-300001',  5, N'Germany',        N'Motor',    'EUR',  40000.00, 500.00, DATEADD(MONTH, -7, CAST(@now AS DATE)), DATEADD(MONTH, 5, CAST(@now AS DATE))),
 ( 6, N'POL-DE-300002',  6, N'Germany',        N'Property', 'EUR', 250000.00, 750.00, DATEADD(MONTH,-11, CAST(@now AS DATE)), DATEADD(MONTH, 1, CAST(@now AS DATE))),
 ( 7, N'POL-FR-400001',  7, N'France',         N'Motor',    'EUR',  20000.00, 400.00, DATEADD(MONTH, -5, CAST(@now AS DATE)), DATEADD(MONTH, 7, CAST(@now AS DATE))),
 ( 8, N'POL-FR-400002',  8, N'France',         N'Property', 'EUR', 200000.00, 600.00, DATEADD(MONTH, -3, CAST(@now AS DATE)), DATEADD(MONTH, 9, CAST(@now AS DATE))),
 ( 9, N'POL-ES-500001',  9, N'Spain',          N'Property', 'EUR', 350000.00, 600.00, DATEADD(MONTH, -8, CAST(@now AS DATE)), DATEADD(MONTH, 4, CAST(@now AS DATE))),
 (10, N'POL-ES-500002', 10, N'Spain',          N'Motor',    'EUR',  25000.00, 300.00, DATEADD(MONTH, -1, CAST(@now AS DATE)), DATEADD(MONTH,11, CAST(@now AS DATE))),
 (11, N'POL-NL-600001', 11, N'Netherlands',    N'Travel',   'EUR',   7500.00, 100.00, DATEADD(MONTH, -2, CAST(@now AS DATE)), DATEADD(MONTH,10, CAST(@now AS DATE))),
 (12, N'POL-NL-600002', 12, N'Netherlands',    N'Motor',    'EUR',  35000.00, 350.00, DATEADD(MONTH, -6, CAST(@now AS DATE)), DATEADD(MONTH, 6, CAST(@now AS DATE)));
SET IDENTITY_INSERT dbo.Policies OFF;

/* ---------------------------------------------------------------- Claims
   ReportedDaysAgo drives ReportedAt / CreatedAt. The incident happened 1-3 days before it was reported. */
DECLARE @Claims TABLE
(
    Id INT, ClaimNumber NVARCHAR(30), PolicyId INT, ClaimType NVARCHAR(20), Status NVARCHAR(30),
    Description NVARCHAR(2000), IncidentLocation NVARCHAR(200), ReportedDaysAgo INT, IncidentDaysBefore INT,
    EstimatedAmount DECIMAL(18,2), PaidAmount DECIMAL(18,2), AssignedAdjuster NVARCHAR(100),
    LiabilityDecision NVARCHAR(20), LiabilityPercent TINYINT, LiabilityNotes NVARCHAR(1000),
    LastUpdatedDaysAgo INT, Version INT
);

INSERT INTO @Claims VALUES
 ( 1, N'CLM-2026-0001',  1, N'Motor',    N'Submitted',
      N'Rear-ended at traffic lights; rear bumper and boot lid damaged.', N'A64, Leeds',
       1, 1,  4500.00,    0.00, NULL,          N'Pending',  NULL, NULL,                                             1, 1),
 ( 2, N'CLM-2026-0002',  2, N'Property', N'UnderReview',
      N'Burst pipe in loft caused water damage to two bedrooms and ceiling.', N'4 Orchard Close, Bristol',
       6, 2, 18000.00,    0.00, N'Priya Shah', N'Pending',  NULL, N'Awaiting plumber report on cause.',            4, 2),
 ( 3, N'CLM-2026-0003',  3, N'Motor',    N'AwaitingDocuments',
      N'Side-swiped while parked; driver door and wing mirror damaged.', N'Patrick St, Cork',
      15, 1,  3200.00,    0.00, N'Sean Kelly', N'Pending',  NULL, N'Third party details needed.',                  12, 3),
 ( 4, N'CLM-2026-0004',  4, N'Travel',   N'Approved',
      N'Flight cancelled; non-refundable hotel and replacement flight costs.', N'Lisbon Airport',
      10, 3,  1200.00,    0.00, N'Sean Kelly', N'Accepted', 100,  N'Covered under trip cancellation section.',     3, 3),
 ( 5, N'CLM-2026-0005',  5, N'Motor',    N'AwaitingRepair',
      N'Collision with a deer; front bumper, bonnet and headlight damaged.', N'B55, near Cologne',
      25, 1,  6800.00, 2000.00, N'Jonas Weber', N'Accepted', 100, N'Wildlife collision, no third party.',         8, 4),
 ( 6, N'CLM-2026-0006',  6, N'Property', N'Closed',
      N'Storm damage to roof tiles and guttering.', N'Lindenweg 3, Munich',
      60, 2,  9500.00, 9200.00, N'Jonas Weber', N'Accepted', 100, N'Storm confirmed by weather service data.',     20, 5),
 ( 7, N'CLM-2026-0007',  7, N'Motor',    N'Rejected',
      N'Windscreen chip reported as collision damage.', N'Lyon centre',
      30, 2,  2500.00,    0.00, N'Claire Moreau', N'Denied', 0,  N'Damage pre-dates policy start per inspection.', 22, 3),
 ( 8, N'CLM-2026-0008',  9, N'Property', N'UnderReview',
      N'Kitchen fire; extensive smoke and fire damage to kitchen and hallway.', N'Calle Mayor 41, Madrid',
      12, 1, 42000.00,    0.00, N'Elena Ruiz', N'Pending',  NULL, N'Fire brigade report received; loss adjuster visit booked.', 2, 4),
 ( 9, N'CLM-2026-0009', 10, N'Motor',    N'Submitted',
      N'Minor scrape against a pillar in an underground car park.', N'Barcelona',
       3, 1,  1500.00,    0.00, NULL,          N'Pending',  NULL, NULL,                                             3, 1),
 (10, N'CLM-2026-0010', 11, N'Travel',   N'AwaitingDocuments',
      N'Lost luggage on return flight; clothing and electronics.', N'Schiphol Airport',
       9, 1,   800.00,    0.00, N'Pieter Bakker', N'Pending', NULL, N'Need airline property irregularity report.',  8, 3),
 (11, N'CLM-2026-0011',  8, N'Property', N'AwaitingRepair',
      N'Fallen tree damaged garden wall and conservatory.', N'3 Avenue Victor Hugo, Bordeaux',
      20, 2, 12000.00, 5000.00, N'Claire Moreau', N'Partial', 70, N'Tree on neighbour''s land; 30% recovery pursued.', 6, 4),
 (12, N'CLM-2026-0012', 12, N'Motor',    N'Approved',
      N'Hail damage to roof and bonnet.', N'Utrecht',
       8, 1,  5600.00,    0.00, N'Pieter Bakker', N'Accepted', 100, N'Hail event confirmed.',                        2, 3);

SET IDENTITY_INSERT dbo.Claims ON;
INSERT INTO dbo.Claims
    (Id, ClaimNumber, PolicyId, ClaimType, Status, Description, IncidentDate, IncidentLocation, ReportedAt,
     EstimatedAmount, PaidAmount, AssignedAdjuster, LiabilityDecision, LiabilityPercent, LiabilityNotes,
     CreatedAt, UpdatedAt, Version)
SELECT Id, ClaimNumber, PolicyId, ClaimType, Status, Description,
       CAST(DATEADD(DAY, -(ReportedDaysAgo + IncidentDaysBefore), @now) AS DATE),
       IncidentLocation,
       DATEADD(DAY, -ReportedDaysAgo, @now),
       EstimatedAmount, PaidAmount, AssignedAdjuster, LiabilityDecision, LiabilityPercent, LiabilityNotes,
       DATEADD(DAY, -ReportedDaysAgo, @now),
       DATEADD(DAY, -LastUpdatedDaysAgo, @now),
       Version
FROM @Claims;
SET IDENTITY_INSERT dbo.Claims OFF;

/* ---------------------------------------------------------------- ClaimEvents (status history)
   DaysAgo is relative to now. The last status change of each claim matches its LastUpdatedDaysAgo above. */
INSERT INTO dbo.ClaimEvents (ClaimId, EventType, FromStatus, ToStatus, Comment, PerformedBy, OccurredAt)
SELECT ClaimId, EventType, FromStatus, ToStatus, Comment, PerformedBy, DATEADD(DAY, -DaysAgo, @now)
FROM (VALUES
 -- 1: Submitted
 ( 1, N'Created',       NULL,                 N'Submitted',         N'Claim reported via web form.',          N'System',        1),
 -- 2: Submitted -> UnderReview
 ( 2, N'Created',       NULL,                 N'Submitted',         N'Claim reported by phone.',              N'System',        6),
 ( 2, N'StatusChanged', N'Submitted',         N'UnderReview',       N'Assigned for review.',                  N'Priya Shah',    4),
 -- 3: -> UnderReview -> AwaitingDocuments
 ( 3, N'Created',       NULL,                 N'Submitted',         N'Claim reported via web form.',          N'System',       15),
 ( 3, N'StatusChanged', N'Submitted',         N'UnderReview',       N'Assigned for review.',                  N'Sean Kelly',   14),
 ( 3, N'StatusChanged', N'UnderReview',       N'AwaitingDocuments', N'Requested photos and third party details.', N'Sean Kelly', 12),
 -- 4: -> UnderReview -> Approved
 ( 4, N'Created',       NULL,                 N'Submitted',         N'Claim reported via app.',               N'System',       10),
 ( 4, N'StatusChanged', N'Submitted',         N'UnderReview',       N'Assigned for review.',                  N'Sean Kelly',    7),
 ( 4, N'StatusChanged', N'UnderReview',       N'Approved',          N'Receipts verified.',                    N'Sean Kelly',    3),
 -- 5: -> UnderReview -> Approved -> AwaitingRepair
 ( 5, N'Created',       NULL,                 N'Submitted',         N'Claim reported by phone.',              N'System',       25),
 ( 5, N'StatusChanged', N'Submitted',         N'UnderReview',       N'Assigned for review.',                  N'Jonas Weber',  23),
 ( 5, N'StatusChanged', N'UnderReview',       N'Approved',          N'Engineer report agrees with estimate.', N'Jonas Weber',  15),
 ( 5, N'StatusChanged', N'Approved',          N'AwaitingRepair',    N'Booked with partner repairer; interim payment made.', N'Jonas Weber', 8),
 -- 6: -> UnderReview -> Approved -> AwaitingRepair -> Closed
 ( 6, N'Created',       NULL,                 N'Submitted',         N'Claim reported via web form.',          N'System',       60),
 ( 6, N'StatusChanged', N'Submitted',         N'UnderReview',       N'Assigned for review.',                  N'Jonas Weber',  58),
 ( 6, N'StatusChanged', N'UnderReview',       N'Approved',          N'Storm event verified.',                 N'Jonas Weber',  50),
 ( 6, N'StatusChanged', N'Approved',          N'AwaitingRepair',    N'Roofer appointed.',                     N'Jonas Weber',  45),
 ( 6, N'StatusChanged', N'AwaitingRepair',    N'Closed',            N'Repairs complete; final payment made.', N'Jonas Weber',  20),
 -- 7: -> UnderReview -> Rejected
 ( 7, N'Created',       NULL,                 N'Submitted',         N'Claim reported via app.',               N'System',       30),
 ( 7, N'StatusChanged', N'Submitted',         N'UnderReview',       N'Assigned for review.',                  N'Claire Moreau',28),
 ( 7, N'StatusChanged', N'UnderReview',       N'Rejected',          N'Damage pre-dates policy start.',        N'Claire Moreau',22),
 -- 8: -> UnderReview -> AwaitingDocuments -> UnderReview
 ( 8, N'Created',       NULL,                 N'Submitted',         N'Claim reported by phone.',              N'System',       12),
 ( 8, N'StatusChanged', N'Submitted',         N'UnderReview',       N'High value - assigned to senior adjuster.', N'Elena Ruiz', 11),
 ( 8, N'StatusChanged', N'UnderReview',       N'AwaitingDocuments', N'Requested fire brigade report.',        N'Elena Ruiz',    9),
 ( 8, N'StatusChanged', N'AwaitingDocuments', N'UnderReview',       N'Fire brigade report received.',         N'Elena Ruiz',    2),
 -- 9: Submitted
 ( 9, N'Created',       NULL,                 N'Submitted',         N'Claim reported via web form.',          N'System',        3),
 -- 10: -> UnderReview -> AwaitingDocuments
 (10, N'Created',       NULL,                 N'Submitted',         N'Claim reported via app.',               N'System',        9),
 (10, N'StatusChanged', N'Submitted',         N'UnderReview',       N'Assigned for review.',                  N'Pieter Bakker', 8),
 (10, N'StatusChanged', N'UnderReview',       N'AwaitingDocuments', N'Requested airline PIR and receipts.',   N'Pieter Bakker', 8),
 -- 11: -> UnderReview -> Approved -> AwaitingRepair
 (11, N'Created',       NULL,                 N'Submitted',         N'Claim reported by phone.',              N'System',       20),
 (11, N'StatusChanged', N'Submitted',         N'UnderReview',       N'Assigned for review.',                  N'Claire Moreau',18),
 (11, N'StatusChanged', N'UnderReview',       N'Approved',          N'Liability split agreed at 70%.',        N'Claire Moreau',10),
 (11, N'StatusChanged', N'Approved',          N'AwaitingRepair',    N'Contractor booked; interim payment made.', N'Claire Moreau', 6),
 -- 12: -> UnderReview -> Approved
 (12, N'Created',       NULL,                 N'Submitted',         N'Claim reported via app.',               N'System',        8),
 (12, N'StatusChanged', N'Submitted',         N'UnderReview',       N'Assigned for review.',                  N'Pieter Bakker', 6),
 (12, N'StatusChanged', N'UnderReview',       N'Approved',          N'Hail event confirmed.',                 N'Pieter Bakker', 2)
) AS e (ClaimId, EventType, FromStatus, ToStatus, Comment, PerformedBy, DaysAgo);

/* ---------------------------------------------------------------- Communications */
INSERT INTO dbo.Communications (ClaimId, Direction, RecipientType, Recipient, Subject, Body, SentBy, SentAt)
SELECT ClaimId, Direction, RecipientType, Recipient, Subject, Body, SentBy, DATEADD(DAY, -DaysAgo, @now)
FROM (VALUES
 ( 3, N'Outbound', N'Claimant', N'Cian Byrne',            N'Documents needed for CLM-2026-0003',
      N'Please send photos of the damage and any details you have for the other vehicle.', N'Sean Kelly', 12),
 ( 5, N'Outbound', N'Repairer', N'Rheinland Karosserie GmbH', N'Repair booking CLM-2026-0005',
      N'Please book the vehicle in for front-end repair per the attached estimate.', N'Jonas Weber', 8),
 ( 5, N'Inbound',  N'Repairer', N'Rheinland Karosserie GmbH', N'RE: Repair booking CLM-2026-0005',
      N'Vehicle booked in; parts on order, expected completion in 10 working days.', N'Jonas Weber', 7),
 ( 8, N'Inbound',  N'Claimant', N'Javier Romero',         N'Fire brigade report',
      N'Attached is the report from the fire brigade as requested.', N'Elena Ruiz', 2),
 (10, N'Outbound', N'Claimant', N'Daan de Vries',         N'Documents needed for CLM-2026-0010',
      N'Please send the airline property irregularity report and receipts for the lost items.', N'Pieter Bakker', 8)
) AS c (ClaimId, Direction, RecipientType, Recipient, Subject, Body, SentBy, DaysAgo);

COMMIT TRANSACTION;

PRINT 'Seed data loaded: 12 claimants, 12 policies, 12 claims.';
GO

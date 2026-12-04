-- 7000000, 7100000, 7120000 and 7135000 come from the brief. The remaining accounts are
-- illustrative ship operating costs.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

INSERT INTO dbo.ChartOfAccounts (AccountNumber, AccountDescription, AccountType, ParentAccountNumber)
VALUES ('7000000', N'OPERATING EXPENSES', 'Parent', NULL);

INSERT INTO dbo.ChartOfAccounts (AccountNumber, AccountDescription, AccountType, ParentAccountNumber)
VALUES
    ('7100000', N'AWARD AND GRANT TO INDIVIDUALS', 'Parent', '7000000'),
    ('7200000', N'CREW EXPENSES',                  'Parent', '7000000'),
    ('7300000', N'REPAIRS AND MAINTENANCE',        'Parent', '7000000'),
    ('7400000', N'STORES AND SUPPLIES',            'Parent', '7000000'),
    ('7500000', N'FUEL AND LUBRICANTS',            'Parent', '7000000'),
    ('7600000', N'INSURANCE',                      'Parent', '7000000');

INSERT INTO dbo.ChartOfAccounts (AccountNumber, AccountDescription, AccountType, ParentAccountNumber)
VALUES
    ('7120000', N'AWARDS',                   'Child', '7100000'),
    ('7135000', N'SCHOLARSHIPS',             'Child', '7100000'),
    ('7140000', N'TRAINING GRANTS',          'Child', '7100000'),
    ('7150000', N'STIPENDS',                 'Child', '7100000'),
    ('7160000', N'WELFARE GRANTS',           'Child', '7100000'),

    ('7210000', N'CREW WAGES',               'Child', '7200000'),
    ('7220000', N'CREW OVERTIME',            'Child', '7200000'),
    ('7230000', N'CREW TRAVEL',              'Child', '7200000'),
    ('7240000', N'VICTUALLING',              'Child', '7200000'),
    ('7250000', N'CREW MEDICAL',             'Child', '7200000'),

    ('7310000', N'HULL MAINTENANCE',         'Child', '7300000'),
    ('7320000', N'MAIN ENGINE',              'Child', '7300000'),
    ('7330000', N'AUXILIARY ENGINES',        'Child', '7300000'),
    ('7340000', N'ELECTRICAL EQUIPMENT',     'Child', '7300000'),
    ('7350000', N'SAFETY EQUIPMENT',         'Child', '7300000'),

    ('7410000', N'DECK STORES',              'Child', '7400000'),
    ('7420000', N'ENGINE STORES',            'Child', '7400000'),
    ('7430000', N'CABIN STORES',             'Child', '7400000'),
    ('7440000', N'PAINT',                    'Child', '7400000'),
    ('7450000', N'CHEMICALS AND GASES',      'Child', '7400000'),

    ('7510000', N'FUEL OIL',                 'Child', '7500000'),
    ('7520000', N'MARINE GAS OIL',           'Child', '7500000'),
    ('7530000', N'CYLINDER OIL',             'Child', '7500000'),
    ('7540000', N'SYSTEM OIL',               'Child', '7500000'),
    ('7550000', N'HYDRAULIC OIL AND GREASE', 'Child', '7500000'),

    ('7610000', N'HULL AND MACHINERY',       'Child', '7600000'),
    ('7620000', N'PROTECTION AND INDEMNITY', 'Child', '7600000'),
    ('7630000', N'WAR RISK',                 'Child', '7600000'),
    ('7640000', N'CREW INSURANCE',           'Child', '7600000'),
    ('7650000', N'LOSS OF HIRE',             'Child', '7600000');
GO

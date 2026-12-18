-- =============================================================================
-- 0003 - Table tennis: the only sport at launch (R1), as reference data in every
--    environment. It used to exist only in the demo data (Seed/0001), so a
--    database without `--seed` (staging) had no sport. Same UUId as the demo data,
--    so a database that already has it keeps its row.
-- =============================================================================
INSERT INTO Sports (UUId, Name, Description)
VALUES
    ('bec6d441-53aa-42aa-b420-2ef3f18868d2', 'Table tennis', 'Table tennis')
ON CONFLICT (UUId) DO NOTHING;

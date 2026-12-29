UPDATE
    Terminals
SET
    StoreId = /*@ StoreId */'',
    TerminalNo = /*@ TerminalNo */0,
    Name = /*@ Name */'',
    IsActive = /*@ IsActive */1,
    UpdatedAt = /*@ UpdatedAt */'',
    Version = Version + 1
WHERE
    Id = /*@ Id */''
    AND Version = /*@ Version */0
    AND IsDeleted = 0
RETURNING
    *

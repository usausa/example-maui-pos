UPDATE
    Staff
SET
    Code = /*@ Code */'',
    Name = /*@ Name */'',
    Role = /*@ Role */'',
    StoreId = /*@ StoreId */'',
    IsActive = /*@ IsActive */1,
    UpdatedAt = /*@ UpdatedAt */'',
    Version = Version + 1
WHERE
    Id = /*@ Id */''
    AND Version = /*@ Version */0
    AND IsDeleted = 0
RETURNING
    *

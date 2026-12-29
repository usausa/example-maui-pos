UPDATE
    Customers
SET
    Code = /*@ Code */'',
    Name = /*@ Name */'',
    Kana = /*@ Kana */'',
    Phone = /*@ Phone */'',
    Email = /*@ Email */'',
    PostalCode = /*@ PostalCode */'',
    Address = /*@ Address */'',
    BirthDate = /*@ BirthDate */'',
    Note = /*@ Note */'',
    UpdatedAt = /*@ UpdatedAt */'',
    Version = Version + 1
WHERE
    Id = /*@ Id */''
    AND Version = /*@ Version */0
    AND IsDeleted = 0
RETURNING
    *

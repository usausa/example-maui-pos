UPDATE
    Stores
SET
    Code = /*@ Code */'',
    Name = /*@ Name */'',
    PostalCode = /*@ PostalCode */'',
    Address = /*@ Address */'',
    Phone = /*@ Phone */'',
    RegistrationNo = /*@ RegistrationNo */'',
    ReceiptHeader = /*@ ReceiptHeader */'',
    ReceiptFooter = /*@ ReceiptFooter */'',
    TimeZone = /*@ TimeZone */'',
    IsActive = /*@ IsActive */1,
    UpdatedAt = /*@ UpdatedAt */'',
    Version = Version + 1
WHERE
    Id = /*@ Id */''
    AND Version = /*@ Version */0
    AND IsDeleted = 0
RETURNING
    *

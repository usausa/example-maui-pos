UPDATE
    TaxRates
SET
    Code = /*@ Code */'',
    Name = /*@ Name */'',
    Rate = /*@ Rate */0,
    Kind = /*@ Kind */'',
    IsDefault = /*@ IsDefault */1,
    SortOrder = /*@ SortOrder */0,
    UpdatedAt = /*@ UpdatedAt */'',
    Version = Version + 1
WHERE
    Id = /*@ Id */''
    AND Version = /*@ Version */0
    AND IsDeleted = 0
RETURNING
    *

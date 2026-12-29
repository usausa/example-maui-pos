UPDATE
    PaymentMethods
SET
    Code = /*@ Code */'',
    Name = /*@ Name */'',
    ShortName = /*@ ShortName */'',
    Kind = /*@ Kind */'',
    AllowsChange = /*@ AllowsChange */1,
    RequiresReference = /*@ RequiresReference */1,
    IsActive = /*@ IsActive */1,
    SortOrder = /*@ SortOrder */0,
    UpdatedAt = /*@ UpdatedAt */'',
    Version = Version + 1
WHERE
    Id = /*@ Id */''
    AND Version = /*@ Version */0
    AND IsDeleted = 0
RETURNING
    *

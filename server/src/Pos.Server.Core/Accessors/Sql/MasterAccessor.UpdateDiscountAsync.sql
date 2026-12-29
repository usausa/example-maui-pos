UPDATE
    Discounts
SET
    Code = /*@ Code */'',
    Name = /*@ Name */'',
    Type = /*@ Type */'',
    Value = /*@ Value */0,
    Scope = /*@ Scope */'',
    RequiresApproval = /*@ RequiresApproval */1,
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

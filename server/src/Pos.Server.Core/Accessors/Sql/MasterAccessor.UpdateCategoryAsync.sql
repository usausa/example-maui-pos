UPDATE
    Categories
SET
    Code = /*@ Code */'',
    Name = /*@ Name */'',
    ParentId = /*@ ParentId */'',
    SortOrder = /*@ SortOrder */0,
    UpdatedAt = /*@ UpdatedAt */'',
    Version = Version + 1
WHERE
    Id = /*@ Id */''
    AND Version = /*@ Version */0
    AND IsDeleted = 0
RETURNING
    *

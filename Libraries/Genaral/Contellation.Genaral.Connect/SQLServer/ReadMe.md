# SQLServer 

```

// ===== SELECT =====
var condition = new En_DA { CO_DACode = "test", Status = 1 };
string select = SqlQueryBuilder.BuildSelect(condition);
// SELECT * FROM [CO_DA] WHERE [CO_DACode] = N'test' AND [Status] = 1

// ===== INSERT VALUES =====
string insert = SqlQueryBuilder.BuildInsert(entity);

// ===== INSERT SELECT =====
string insertSelect = SqlQueryBuilder.BuildInsertSelect(entity, "CO_DA_Temp", condition);

// ===== UPDATE =====
string update1 = SqlQueryBuilder.BuildUpdate(entity, primaryKey: "CO_DACode");
string update2 = SqlQueryBuilder.BuildUpdate(entity, condition);

// ===== DELETE =====
string delete1 = SqlQueryBuilder.BuildDelete(entity, primaryKey: "CO_DACode");
string delete2 = SqlQueryBuilder.BuildDeleteByCondition(condition);

// ===== EXECUTE SP =====
var spParam = new { CO_DACode = "test", UserName = "admin", IsActive = 1 };
string exec = SqlQueryBuilder.BuildExecute("usp_UpdateCO_DA", spParam);
// EXEC [usp_UpdateCO_DA] @CO_DACode = N'test', @UserName = N'admin', @IsActive = 1

```



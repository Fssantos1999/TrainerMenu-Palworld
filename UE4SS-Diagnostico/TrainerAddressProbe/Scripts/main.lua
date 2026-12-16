local function emit(message)
    print("[TrainerAddressProbe] " .. tostring(message) .. "\n")
end

local function addressOf(value)
    if value == nil then return "nil" end
    local ok, address = pcall(function() return value:GetAddress() end)
    if ok then return string.format("0x%X", address) end
    return tostring(value)
end

local function readProperty(object, name)
    local ok, value = pcall(function() return object[name] end)
    if not ok then return "<unavailable>" end
    if value == nil then return "nil" end
    return addressOf(value)
end

local function dumpClass(className)
    local ok, class = pcall(function() return StaticFindObject("/Script/" .. className) end)
    if not ok or class == nil or not class:IsValid() then
        emit("CLASS " .. className .. " not found")
        return
    end

    emit("CLASS " .. class:GetFullName() .. " @ " .. addressOf(class))
    local classOk, err = pcall(function()
        class:ForEachProperty(function(property)
            emit(string.format("  FIELD +0x%X %s %s", property:GetOffset_Internal(),
                property:GetClass():GetFName():ToString(), property:GetFName():ToString()))
        end)
    end)
    if not classOk then emit("  property enumeration failed: " .. tostring(err)) end
end

local function dumpInstances(className, properties)
    local ok, objects = pcall(function() return FindAllOf(className) end)
    if not ok or objects == nil then
        emit("INSTANCES " .. className .. " unavailable")
        return
    end

    emit("INSTANCES " .. className .. " count=" .. #objects)
    for index, object in ipairs(objects) do
        if index > 24 then break end
        local valid, isValid = pcall(function() return object:IsValid() end)
        if valid and isValid then
            emit("  OBJECT " .. object:GetFullName() .. " @ " .. addressOf(object))
            for _, propertyName in ipairs(properties or {}) do
                emit("    " .. propertyName .. " = " .. readProperty(object, propertyName))
            end
        end
    end
end

local function runProbe()
    emit("===== Palworld SDK runtime probe =====")
    for _, className in ipairs({
        "Pal.PalMapObjectManager", "Pal.PalBuildOperator", "Pal.PalBuildObjectDataMap",
        "Engine.CompositeDataTable", "Engine.DataTable", "Pal.PalMasterDataTables",
        "Pal.PalMasterDataTableAccess_ItemRecipe", "Pal.PalMapObjectWorkeeModule",
        "Pal.PalMapObjectModel", "Pal.PalMapObjectConcreteModelBase"
    }) do
        dumpClass(className)
    end

    dumpInstances("PalMapObjectManager", {"BuildOperator"})
    dumpInstances("PalBuildOperator", {"DataMap"})
    dumpInstances("PalBuildObjectDataMap", {"BuildObjectDataIdMap", "BuildMapObjectIds"})
    dumpInstances("PalMasterDataTables", {"ItemRecipeDataTable", "Access_ItemRecipeDataTable"})
    dumpInstances("PalMasterDataTableAccess_ItemRecipe", {"DataTable"})
    dumpInstances("CompositeDataTable", {"RowStruct", "ParentTables"})
    dumpInstances("DataTable", {"RowStruct", "RowMap"})
    dumpInstances("PalMapObjectWorkeeModule", {"WorkeeModuleCache"})
    dumpInstances("PalMapObjectModel", {"WorkeeModule"})
    dumpInstances("PalMapObjectConcreteModelBase", {"ModelMap"})
    emit("===== probe complete =====")
end

RegisterHook("/Script/Engine.GameModeBase:StartPlay", function(self)
    ExecuteInGameThread(runProbe)
end)
RegisterHook("/Script/Engine.PlayerController:ClientRestart", function(self, newPawn)
    ExecuteInGameThread(runProbe)
end)
RegisterKeyBind(Key.F8, runProbe)

emit("Loaded. Running once now; press F8 to dump again after loading a solo save.")
ExecuteInGameThread(runProbe)

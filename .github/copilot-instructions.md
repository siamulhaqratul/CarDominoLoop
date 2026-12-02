
# Copilot Instructions

This project follows strict coding principles for maintainable, scalable, and clean C# code in Unity.


## Field Naming
- All class-level fields must be renamed to `_camelCase` (e.g., `_health`, `_score`) as part of Ratul Structure. Always update all usages throughout the file when applying Ratul Structure.
- Constants use `ALL_CAPS_WITH_UNDERSCORES` (e.g., `MAX_HEALTH`, `TARGET_SCAN_INTERVAL`). Always update all usages throughout the file when applying Ratul Structure.
- Readonly fields must use `_camelCase` naming, must NOT be static, and must be placed in a dedicated section: `// ========================= READONLY FIELDS ======================`. Do not remove user comments (such as region comments) when refactoring or reorganizing fields.



## Code Structure

-- For any fields (including constants and readonly), place a descriptive comment on its own line directly above the field declaration (not inline) only if documentation is requested. Do not do this for properties or events.
-- Use visually distinct and prominent section headers for all code sections. Example: `// =========================== CONSTANTS ===========================` or similar long divider style. Add a blank line after every code section header for clarity and separation.
-- For any fields (including constants and readonly), do NOT include a descriptive comment above the field declaration unless you specifically request documentation (e.g., by saying "Do Ratul Documentation"). Never add field comments by default.
-- Only include section headers if there are actual fields or methods in that section.
-- Do not add `[Header]` or `[Tooltip]` attributes during Ratul Structure. Only add Inspector attributes when explicitly requested (e.g., "Do Ratul Documentation" or "add Inspector docs"). Do not add single-line comments for `[SerializeField]` fields.
-- Use one-line XML summary comments for properties, methods, and events (e.g., `/// <summary>Damage dealt per attack.</summary>`), except for Unity callback methods (e.g., Start, Awake, Update, FixedUpdate).
-- For methods with parameters, include `<param>` tags for each parameter.
-- Use clear, descriptive variable names (avoid single-letter names).
-- When a class implements `IInitializable`, explicitly implement the interface members and place them under a dedicated section header:
   - Section header: `// ======================= INTERFACE INITIALIZE FIELDS ====================`
   - Explicit members (adjust values per class):
     `InitCategory IInitializable.Category => InitCategory.Manager;`
     `int IInitializable.OrderInCategory => 1;`
-- Organize code into the following clear sections (only include if used):
  - // ======================= INTERFACE INITIALIZE FIELDS ====================
  - // =========================== CONSTANTS ===========================
  - // ======================= STATIC FIELDS ===========================
  - // ========================= READONLY FIELDS =======================
  - // ================= SERIALIZED FIELDS (INSPECTOR) =================
  - // =================== PRIVATE/PROTECTED FIELDS ====================
  - // =========================== PROPERTIES ==========================
  - // ============================ EVENTS =============================
  - // ========================= INITIALIZE METHODS ====================
  - // ======================= UNITY CALLBACKS =========================
  - // ========================= PUBLIC METHODS ========================
  - // ========================= STATIC METHODS ========================
  - // ========================= PRIVATE METHODS =======================
  - // ======================== ABSTRACT METHODS =======================

### Example

See `Assets/Scripts/SampleCode.cs` for a complete sample to follow for Ratul Structure and Documentation.

```csharp
// ...see full example in Assets/Scripts/SampleCode.cs...
```

## General Practices
Do not add any documentation comments (including XML summary, method, or property comments) in scripts unless the user specifically requests documentation. Only add documentation if the user says "Do Ratul Documentation" or otherwise asks for it.
-- Do not add `[Header]` or `[Tooltip]` by default. Only add them when explicitly requested as part of documentation.
-- Use properties instead of public fields.
-- Avoid magic numbers and strings; use named constants.
- Use the most restrictive access modifier possible.
- Keep methods short and focused.

## Unity-Specific Clean Code Best Practices
- Use `[Header]` to organize serialized fields in the Inspector only when explicitly requested. Do not add by default during Ratul Structure.
- Cache components and frequently used GameObjects in `Start`.
- Cache `transform` instead of accessing it repeatedly.
- Use `Start` for initialization; avoid `Awake` unless necessary.
- Avoid using `Find` or `FindObjectOfType` for lookups.
- Avoid heavy logic in `Update`.
- Use `FixedUpdate` for physics-related logic.
- Use events instead of polling every frame.
- Separate input handling from movement logic.
- Use `ScriptableObject` for data-driven design.
- Use object pooling for frequently spawned objects.
- Use coroutines for delayed or repeated actions.
- Follow component-based architecture.
- Use curly braces for all control statements, except guard clauses.
- Extract complex conditions/expressions into well-named variables or methods.
- Use string interpolation (`$""`) for clarity.
- Use `var` wisely.
- Use clear, descriptive variable names (avoid single-letter names).
- One class, enum, interface, or abstract per file.

## How to Apply
- When starting a new session, ask the assistant to "read copilot-instructions.md" to apply these rules.
- For refactoring, say: "Do Ratul Structure".
- For documentation, say: "Do Ratul Documentation" (documentation will only be added or updated if you give this command). Inspector attributes like `[Header]` and `[Tooltip]` are considered documentation and are only added when you request documentation.

---
For more details or updates, edit this file.

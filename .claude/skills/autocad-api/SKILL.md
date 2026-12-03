---
name: autocad-api
description: AutoCAD .NET API patterns — layers, primitives (Line/Circle/Polyline with bulge arcs), DBText/MText and text styles, blocks with attributes, annotative blocks and annotation scales (CANNOSCALE). Use whenever writing or reviewing code in LP.Plugin (net48 + net8.0-windows) that touches AutoCAD (Database, Transaction, Entity, BlockTableRecord, LayerTable, AnnotationScale).
---

# AutoCAD .NET API

Working rules and ready-to-copy helpers for AutoCAD .NET code. The logic comes from the consolidated guides in
`D:\Vitali.Siamashka\Autodesk` (`layers-general-guide.md`, `primitives-guide.md`, `text-guide.md`,
`blocks-guide.md`, `annotation-scales-guide.md`).

## Target project

All code from this skill goes into `LP.Plugin`: one SDK project, `net8.0-windows;net48`, `UseWPF`.
`net48` → `AutoCAD.NET` 24.3.0 (AutoCAD 2024); `net8.0-windows` → `AutoCAD.NET` + `AutoCAD.NET.Core` 25.0.0
(AutoCAD 2025+); `ExcludeAssets=runtime`. **LangVersion 12, ImplicitUsings, Nullable enabled.**
The helpers in `examples/` correspond to the plugin's `Acad/` folder (namespace `LP.Plugin.Acad`).

## Writing code that compiles for both targets

- C# 12 syntax is fine on both (file-scoped namespaces, target-typed `new()`, pattern matching, switch expressions,
  collection expressions, nullable annotations). Avoid features needing runtime types missing in net48: `init`/records
  (no `IsExternalInit`), `required`, `Index`/`Range` (`^1`, `..`), default interface members.
- Avoid BCL APIs absent in net48: `Math.Clamp`, `ArgumentNullException.ThrowIfNull`, `string.Contains(char)`,
  `string.Contains(string, StringComparison)`, `Dictionary.GetValueOrDefault`, `HashSet(capacity)`, `KeyValuePair` deconstruction,
  and the nullable attributes (`[NotNullWhen]`, `[MaybeNull]` … — not in net48 without a polyfill).
- **`Application`: use `Autodesk.AutoCAD.ApplicationServices.Core.Application`** (in AcCoreMgd). The full
  `Autodesk.AutoCAD.ApplicationServices.Application` lives in AcMgd; use it only for what Core lacks
  (e.g. `ShowModelessWindow`). Alias: `using AcApp = Autodesk.AutoCAD.ApplicationServices.Core.Application;`.
  `Document`, `DocumentCollection`, `Editor`, `CommandMethod`, `CommandClass` are all in AcCoreMgd.
- Version-specific code: `#if NET8_0_OR_GREATER` (AutoCAD 2025+) / `#else` (AutoCAD 2024).
- Nullable: lookups return `T?` / `ObjectId.Null`; never pass `null!` to AutoCAD setters; `ObjectId` is a struct.

## Non-negotiable rules (all guides agree)

1. **Every read/write happens inside a `Transaction`**, and `tr.Commit()` is called explicitly — an uncommitted
   transaction rolls everything back.
2. **Open for read, upgrade for write.** Symbol tables `ForRead`, then `UpgradeOpen()` only to add a record.
3. **New objects:** `space.AppendEntity(ent)` / `table.Add(rec)` **then** `tr.AddNewlyCreatedDBObject(x, true)`.
   An entity created with `new` but never added must be disposed.
4. **`table.Has(name)` before `table[name]`** (else `eKeyNotFound`); names are case-insensitive; validate new names
   with `SymbolUtilityServices.ValidateSymbolName(name, false)`.
5. **Layer / linetype / style must exist** before assigning `Entity.Layer`, `.Linetype`, `.TextStyleId`.
6. **Lock the document** outside a `[CommandMethod]` (modeless windows, palettes, events): `using (doc.LockDocument())`.
7. **Locked layers:** `tr.GetObject(id, OpenMode.ForWrite, false, true)` or catch `ErrorStatus.OnLockedLayer`.
8. Alias `using AcException = Autodesk.AutoCAD.Runtime.Exception;` (implicit usings bring `System` in).
   `FontDescriptor` needs `using FontDescriptor = Autodesk.AutoCAD.GraphicsInterface.FontDescriptor;`
   (a full `using ...GraphicsInterface;` makes `Polyline` ambiguous).
9. **Angles are radians**; format numbers with `CultureInfo.InvariantCulture`.
10. **No exceptions escaping commands:** commands catch and print via `ed.WriteMessage`.

## Cheat sheet

| Task | API | Details |
| --- | --- | --- |
| Layer exists / id | `LayerTable.Has(name)` / `lt[name]` | [layers](references/layers.md) |
| Create layer | `new LayerTableRecord{Name, Color}` → `lt.Add` → `AddNewlyCreatedDBObject` | [layers](references/layers.md) |
| Current layer | `db.Clayer = id` (frozen layer cannot be current) | [layers](references/layers.md) |
| Freeze / no-plot / lock / off | `IsFrozen` / `IsPlottable` / `IsLocked` / `IsOff` | [layers](references/layers.md) |
| Delete layer | not 0/Defpoints/current → `db.Purge(ids)` → `Erase(true)` | [layers](references/layers.md) |
| Line / Circle | `new Line(p1,p2)` / `new Circle(c, Vector3d.ZAxis, r)` | [primitives](references/primitives.md) |
| Polyline | `new Polyline()` + `AddVertexAt(i, pt2d, bulge, 0, 0)`; `Closed = true` | [primitives](references/primitives.md) |
| Arc segment | bulge = `tan(θ/4)` on the segment's **start** vertex | [primitives](references/primitives.md) |
| Move/rotate/scale | `Entity.TransformBy(Matrix3d.*)` | [primitives](references/primitives.md) |
| Single-line text | `DBText` (`Position`, `Height`, `AlignmentPoint` + `AdjustAlignment`) | [text](references/text.md) |
| Multiline text | `MText` (`Location`, `TextHeight`, `Width`, `Attachment`, `\P`) | [text](references/text.md) |
| Text style | `TextStyleTableRecord` (`Font` / `FileName`), `db.Textstyle` | [text](references/text.md) |
| Block definition | `BlockTableRecord{Name, Origin}` → `bt.Add` → `AppendEntity` | [blocks](references/blocks.md) |
| Insert block | `new BlockReference(pos, btrId)` **+ attribute references manually** | [blocks](references/blocks.md) |
| Annotative block | `btr.Annotative = AnnotativeStates.True` + scale on every reference | [blocks](references/blocks.md) |
| Current annotation scale | `db.Cannoscale` / `CANNOSCALE` | [scales](references/annotation-scales.md) |
| Scale list | `db.ObjectContextManager.GetContextCollection("ACDB_ANNOTATIONSCALES")` | [scales](references/annotation-scales.md) |

## How to use this skill

1. Read the reference in `references/` for the area you touch — each lists rules, the canonical snippet and the
   error table:
   - [`layers.md`](references/layers.md) — `LayerTable` / `LayerTableRecord`: find, create, current, freeze / plot /
     lock / off, delete, selection by layer.
   - [`primitives.md`](references/primitives.md) — `Line`, `Circle`, `Polyline`: vertices, bulge arcs, transforms.
   - [`text.md`](references/text.md) — `DBText`, `MText`, text styles, annotative text.
   - [`blocks.md`](references/blocks.md) — block definitions, references, attributes, annotative blocks.
   - [`annotation-scales.md`](references/annotation-scales.md) — the scale list, `CANNOSCALE`, scale contexts on
     objects, units.
2. Prefer the helpers in `examples/` over raw API code. They are C# 12, nullable-clean, rely on implicit usings and
   compile for both targets:
   - `LayerHelper.cs` — find / create / delete / current / freeze / plot / lock.
   - `PrimitivesHelper.cs` — lines, circles, polylines, bulge math, transforms.
   - `TextHelper.cs` — DBText, MText, annotative labels, text styles, bulk edit.
   - `BlockHelper.cs` — definitions, references, attributes, annotative blocks.
   - `ScaleHelper.cs` — annotation scales and scale contexts on objects.
3. Helpers take `(Transaction tr, Database db, ...)` to compose many operations in **one** transaction (preferred in
   commands: one undo step), plus self-contained wrappers for one-off calls (AutoCAD nests transactions).

## Drawing conventions

- Geometry is drawn 1:1 in model units and is never annotative; markers and labels are annotative with sizes in
  **paper millimetres**.

## Common errors (quick lookup)

| Error | Cause / fix |
| --- | --- |
| `eKeyNotFound` | layer/block/style/linetype missing — `Has()` first, create it |
| `eDuplicateRecordName` | record with this (case-insensitive) name already exists |
| `eWasOpenForRead` | `UpgradeOpen()` or open `ForWrite` |
| `eOnLockedLayer` | unlock layer or `GetObject(id, ForWrite, false, true)` |
| `eWasErased` | check `id.IsErased` |
| `eLockViolation` | modifying from modeless UI without `doc.LockDocument()` |
| `Application` ambiguous or missing | use `ApplicationServices.Core.Application` (alias `AcApp`) |
| Changes vanish | transaction not committed |
| Block inserted without attributes | `AttributeReference`s must be created from definitions |
| Annotative object at wrong size | no context for the current scale — add one |

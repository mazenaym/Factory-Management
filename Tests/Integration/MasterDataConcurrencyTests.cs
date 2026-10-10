using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Controllers;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Tests.Integration;

public static class MasterDataConcurrencyTests
{
    private static object Copy(object form) => JsonSerializer.Deserialize(JsonSerializer.Serialize(form, form.GetType()), form.GetType())!;
    private static void Set(object form, string field, object? value) => form.GetType().GetProperty(field)!.SetValue(form, value);
    private static T Get<T>(object form, string field) => (T)form.GetType().GetProperty(field)!.GetValue(form)!;

    private static Task<int> Save(IServiceProvider services, object form) => form switch
    {
        EditItemViewModel f => services.GetRequiredService<ItemService>().Save(f),
        EditSupplierViewModel f => services.GetRequiredService<SupplierService>().Save(f),
        EditCustomerViewModel f => services.GetRequiredService<CustomerService>().Save(f),
        EditWorkerViewModel f => services.GetRequiredService<WorkerService>().Save(f),
        _ => throw new InvalidOperationException()
    };

    private static Controller ControllerFor(IServiceProvider services, object form)
    {
        Controller controller = form switch
        {
            EditItemViewModel => ActivatorUtilities.CreateInstance<ItemsController>(services),
            EditSupplierViewModel => ActivatorUtilities.CreateInstance<SuppliersController>(services),
            EditCustomerViewModel => ActivatorUtilities.CreateInstance<CustomersController>(services),
            EditWorkerViewModel => ActivatorUtilities.CreateInstance<WorkersController>(services),
            _ => throw new InvalidOperationException()
        };
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { RequestServices = services },
            RouteData = new Microsoft.AspNetCore.Routing.RouteData(),
            ActionDescriptor = new Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor()
        };
        return controller;
    }

    private static Task<IActionResult> ReadPage(Controller controller, int id) => controller switch
    {
        ItemsController c => c.Edit(id), SuppliersController c => c.Edit(id),
        CustomersController c => c.Edit(id), WorkersController c => c.Edit(id),
        _ => throw new InvalidOperationException()
    };

    private static Task<IActionResult> PostPage(Controller controller, object form) => (controller, form) switch
    {
        (ItemsController c, EditItemViewModel f) => c.Edit(f),
        (SuppliersController c, EditSupplierViewModel f) => c.Edit(f),
        (CustomersController c, EditCustomerViewModel f) => c.Edit(f),
        (WorkersController c, EditWorkerViewModel f) => c.Edit(f),
        _ => throw new InvalidOperationException()
    };

    public static async Task Run(ApplicationDbContext db, IServiceProvider services, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        IServiceScope Scope()
        {
            var scope = services.CreateScope();
            scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(db.Database.GetConnectionString());
            return scope;
        }

        async Task<int> Execute(object form)
        {
            using var scope = Scope();
            return await Save(scope.ServiceProvider, form);
        }

        async Task<object> Page(object type, int id)
        {
            using var scope = Scope();
            var view = (ViewResult)await ReadPage(ControllerFor(scope.ServiceProvider, type), id);
            return view.Model!;
        }

        async Task ExpectConflict(object form, string name)
        {
            var rejected = false;
            try { await Execute(form); }
            catch (DbUpdateConcurrencyException) { rejected = true; }
            check(rejected, name);
        }

        async Task<string> Snapshot(object form, int id)
        {
            object entity = form switch
            {
                EditItemViewModel => await db.Items.AsNoTracking().SingleAsync(x => x.Id == id),
                EditSupplierViewModel or EditCustomerViewModel => await db.Parties.AsNoTracking().SingleAsync(x => x.Id == id),
                EditWorkerViewModel => await db.Set<Worker>().AsNoTracking().SingleAsync(x => x.Id == id),
                _ => throw new InvalidOperationException()
            };
            return JsonSerializer.Serialize(entity, entity.GetType());
        }

        object[] forms =
        [
            new EditItemViewModel { Name = "Version item", Code = "ROW-VERSION", Category = "original category", Notes = "original notes" },
            new EditSupplierViewModel { Name = "Version supplier", Phone = "original phone", Address = "original address", OpeningBalance = 20, Notes = "original notes" },
            new EditCustomerViewModel { Name = "Version customer", Phone = "original phone", Address = "original address", OpeningBalance = 30, Notes = "original notes" },
            new EditWorkerViewModel { Name = "Version worker", Phone = "original phone", WeeklyWage = 700, OvertimeRate = 10, Notes = "original notes" }
        ];
        var ids = new List<int>();
        foreach (var creation in forms)
        {
            var name = creation.GetType().Name;
            var id = await Execute(creation);
            ids.Add(id);
            check(id > 0, name + " creation does not require original version");
            var ledgerCount = await db.Set<LedgerEntry>().CountAsync();
            var first = await Page(creation, id);
            var second = await Page(creation, id);
            var version = Get<string>(first, "OriginalRowVersion");
            check(Convert.FromBase64String(version).Length == 8 && Get<string>(second, "OriginalRowVersion") == version, name + " edit pages carry original SQL rowversion");
            var stale = Copy(second);
            Set(first, "Name", "First edit " + name);
            Set(first, "Notes", "first notes");
            Set(first, "IsActive", false);
            Set(second, "Name", "Second edit " + name);
            Set(second, "Notes", "second notes");

            async Task<bool> Attempt(object form)
            {
                try { await Execute(form); return true; }
                catch (DbUpdateConcurrencyException) { return false; }
            }
            var races = await Task.WhenAll(Attempt(Copy(first)), Attempt(Copy(second)));
            check(races.Count(x => x) == 1, name + " concurrent edits allow one winner");
            var winner = races[0] ? first : second;
            var current = await Page(creation, id);
            check(Get<string>(current, "Name") == Get<string>(winner, "Name") && Get<string>(current, "Notes") == Get<string>(winner, "Notes")
                && Get<bool>(current, "IsActive") == Get<bool>(winner, "IsActive"), name + " preserves all winning edits without mixed fields");
            check(Get<string>(current, "OriginalRowVersion") != version, name + " successful update advances rowversion");
            var saved = await Snapshot(creation, id);

            // The POST loads the latest entity, yet must use the token from the older GET.
            Set(stale, "Name", "Stale overwritten name");
            Set(stale, "Notes", "keep my unsaved notes");
            using (var scope = Scope())
            {
                var controller = ControllerFor(scope.ServiceProvider, stale);
                var result = await PostPage(controller, stale);
                check(result is ViewResult view && ReferenceEquals(view.Model, stale) && !controller.ModelState.IsValid
                    && controller.ModelState.Values.SelectMany(x => x.Errors).Any(x => x.ErrorMessage == RowVersionGuard.ConflictMessage), name + " controller displays clear conflict and preserves submitted form");
                check(Get<string>(stale, "OriginalRowVersion") == version && Get<string>(stale, "Notes") == "keep my unsaved notes", name + " conflict never substitutes a fresh token");
                var retry = await PostPage(controller, stale);
                check(retry is ViewResult, name + " repeated stale submission cannot succeed");
            }
            await ExpectConflict(stale, name + " stale service call is rejected independently of controller");
            check(await Snapshot(creation, id) == saved, name + " rejected update preserves data, audit and version");

            foreach (var token in new string?[] { "", null, "invalid-base64!", Convert.ToBase64String(new byte[7]), Convert.ToBase64String(new byte[9]) })
            {
                var invalid = Copy(current);
                Set(invalid, "OriginalRowVersion", token);
                await reject(() => Execute(invalid), name + " rejects missing or malformed version");
            }
            var forged = Copy(current);
            Set(forged, "OriginalRowVersion", Convert.ToBase64String(new byte[8]));
            await ExpectConflict(forged, name + " well-formed incorrect version fails SQL concurrency check");
            check(await Snapshot(creation, id) == saved, name + " invalid tokens cannot alter data or audit");

            Set(current, "Name", "Reviewed fresh edit " + name);
            using (var scope = Scope())
                check(await PostPage(ControllerFor(scope.ServiceProvider, current), current) is RedirectToActionResult, name + " reopened form can save reviewed changes");
            var latest = await Page(creation, id);
            check(Get<string>(latest, "Name") == Get<string>(current, "Name"), name + " reviewed update persists");
            // Its fields now equal the database, but its original token is stale after saving.
            await ExpectConflict(current, name + " unchanged stale form still executes concurrency check");
            check(await Execute(latest) == id && Get<string>(await Page(creation, id), "OriginalRowVersion") != Get<string>(latest, "OriginalRowVersion"), name + " unchanged fresh form safely advances version");
            check(await db.Set<LedgerEntry>().CountAsync() == ledgerCount, name + " updates and conflicts do not add financial entries");

            var absent = Copy(await Page(creation, id));
            Set(absent, "Id", int.MaxValue);
            await reject(() => Execute(absent), name + " missing target is a controlled validation error");
        }

        var supplierAsCustomer = new EditCustomerViewModel { Id = ids[1], Name = "wrong kind", OriginalRowVersion = Get<string>(await Page(forms[1], ids[1]), "OriginalRowVersion") };
        var customerAsSupplier = new EditSupplierViewModel { Id = ids[2], Name = "wrong kind", OriginalRowVersion = Get<string>(await Page(forms[2], ids[2]), "OriginalRowVersion") };
        await reject(() => Execute(supplierAsCustomer), "customer service cannot update supplier even with matching version");
        await reject(() => Execute(customerAsSupplier), "supplier service cannot update customer even with matching version");

        // Existing inline party creation also remains available without a rowversion.
        using var inlineScope = Scope();
        var inlineSupplier = (SuppliersController)ControllerFor(inlineScope.ServiceProvider, forms[1]);
        var inlineCustomer = (CustomersController)ControllerFor(inlineScope.ServiceProvider, forms[2]);
        check(await inlineSupplier.CreateInline(new CreatePartyInlineViewModel { Name = "Inline supplier with version guard" }) is JsonResult
            && await inlineCustomer.CreateInline(new CreatePartyInlineViewModel { Name = "Inline customer with version guard" }) is JsonResult, "inline party creation remains compatible with edit concurrency protection");
    }
}

using LocalDelivery.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews(o => o.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o => { o.IdleTimeout = TimeSpan.FromMinutes(60); o.Cookie.HttpOnly = true; o.Cookie.IsEssential = true; });
builder.Services.AddSingleton<Db>();

var app = builder.Build();
// Tell the developer in the terminal if the database is missing something the website needs.
DbCheck.Run(app.Services.GetRequiredService<Db>(), app.Logger, builder.Configuration.GetConnectionString("Default") ?? "");
app.UseExceptionHandler("/Home/Error");   // never show a raw SQL error
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.Run();

using backend.Models;
using Microsoft.AspNetCore.Identity;
using static backend.Models.ApplicationUser;

//this file is for placing an admin user in the database (if 0 exist) when the application starts
//the admin credentials are read from the appsettings.Development.json file, under the "AdminSeed" section
//call it RIGHT AFTER "var app = builder.Build();" using "await DbSeeder.SeedAdminAsync(app.Services, app.Configuration);" in Program.cs
//
//put into appsettings.Development.json:
//"AdminSeed": {
//    "Email": "admin@easyfilms.local",
//  "Password": "Admin1234"
//}

namespace backend.Infrastructure
{
    public static class DbSeeder
    {
        public static async Task SeedAdminAsync(IServiceProvider services, IConfiguration config)
        {
            var email = config["AdminSeed:Email"];
            var password = config["AdminSeed:Password"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                return;
            }

            using var scope = services.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            var existingAdmin = await userManager.FindByEmailAsync(email);
            if (existingAdmin != null)
            {
                return;
            }

            var admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                Privilege = ApplicationUser.UserPrivilege.Admin
            };

            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new Exception($"Failed to seed admin user: {errors}");
            }
        }
    }
}
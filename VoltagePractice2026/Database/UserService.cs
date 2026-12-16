using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VoltagePractice2026.Models;

namespace VoltagePractice2026.Database;

public class UserService
{
    private readonly PasswordHasher<User> passwordHasher = new();

    public async Task CreateUserAsync(string username, string password)
    {
        username = username.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(username) || username.Length > 100)
        {
            throw new ArgumentException("Некоректний логін");
        }

        if (string.IsNullOrWhiteSpace(password) || password.Length < 15 || password.Length > 128)
        {
            throw new ArgumentException("Пароль повинен містити від 15 до 128 символів");
        }

        using var db = new AppDbContext();

        bool exists = await db.Users.AnyAsync(x => x.Username == username);

        if (exists)
        {
            throw new InvalidOperationException("Такий користувач вже існує");
        }

        var user = new User
        {
            Username = username
        };

        user.PasswordHash = passwordHasher.HashPassword(user, password);

        db.Users.Add(user);

        await db.SaveChangesAsync();
    }

    public async Task<long?> AuthenticateAsync(string username, string password)
    {
        using var db = new AppDbContext();

        username = username.Trim().ToLowerInvariant();

        var user = await db.Users.FirstOrDefaultAsync(x =>x.Username == username && x.IsActive);

        if (user == null)
            return null;

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);

        if (result == PasswordVerificationResult.Failed)
            return null;

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, password);

            await db.SaveChangesAsync();
        }

        return user.Id;
    }

    public async Task<bool> IsActiveAsync(long userId)
    {
        using var db = new AppDbContext();

        return await db.Users.AnyAsync(x => x.Id == userId && x.IsActive);
    }

    public async Task<bool> ValidateUserAsync(
        string username, string password)
    {
        return await AuthenticateAsync(username, password) != null;
    }

    public async Task SetActiveAsync(long id, bool isActive)
    {
        using var db = new AppDbContext();

        var user = await db.Users.FindAsync(id);

        if (user == null)
            return;

        user.IsActive = isActive;

        await db.SaveChangesAsync();
    }

    public async Task DeleteUserAsync(long id)
    {
        using var db = new AppDbContext();

        var user = await db.Users.FindAsync(id);

        if (user == null)
            return;

        db.Users.Remove(user);

        await db.SaveChangesAsync();
    }

    public async Task<List<User>> GetUsersAsync()
    {
        using var db = new AppDbContext();

        return await db.Users
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new User
            {
                Id = x.Id,
                Username = x.Username,
                IsActive = x.IsActive,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync();
    }
}
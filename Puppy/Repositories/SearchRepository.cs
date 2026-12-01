using Microsoft.EntityFrameworkCore;
using Puppy.Data;
using Puppy.Models;
using Puppy.Repositories.Interfaces;

namespace Puppy.Repositories;

public class SearchRepository : ISearchRepository
{
    private readonly AppDbContext _context;

    public SearchRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Post>> SearchPosts(string query)
    {
        var q = query.Trim().ToLower();
        return await _context.Post
            .Include(x => x.User)
            .Where(p => p.Title.ToLower().Contains(q) ||
                        (p.Description != null && p.Description.ToLower().Contains(q)))
            .OrderByDescending(p => p.UploadDate)
            .ToListAsync();
    }

    public async Task<IEnumerable<User>> SearchUsers(string query)
    {
        var q = query.Trim().TrimStart('@').ToLower();
        // Id 0 is the built-in PetPaw system account, not a real user.
        return await _context.Users
            .Where(u => u.Id != 0 &&
                        (u.Username.ToLower().Contains(q) ||
                         u.FirstName.ToLower().Contains(q) ||
                         u.LastName.ToLower().Contains(q) ||
                         (u.FirstName + " " + u.LastName).ToLower().Contains(q)))
            .ToListAsync();
    }
}

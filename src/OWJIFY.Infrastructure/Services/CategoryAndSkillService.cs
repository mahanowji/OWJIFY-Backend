using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OWJIFY.Application.Common.Exceptions;
using OWJIFY.Application.DTOs.Categories;
using OWJIFY.Application.Interfaces.Repositories;
using OWJIFY.Application.Interfaces.Services;
using OWJIFY.Domain.Entities;
using OWJIFY.Infrastructure.Data;

namespace OWJIFY.Infrastructure.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepo;
    private readonly ApplicationDbContext _context;

    public CategoryService(ICategoryRepository categoryRepo, ApplicationDbContext context)
    {
        _categoryRepo = categoryRepo;
        _context = context;
    }

    public async Task<List<CategoryDto>> GetAllCategoriesAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var categories = await _categoryRepo.GetCategoriesWithSubCategoriesAsync(includeInactive, cancellationToken);
        return categories.Select(MapToDto).ToList();
    }

    public async Task<CategoryDto> GetCategoryByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _context.Categories
            .Include(c => c.SubCategories)
            .Include(c => c.Skills)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (category == null)
            throw new NotFoundException(nameof(Category), id);

        return MapToDto(category);
    }

    public async Task<CategoryDto> GetCategoryBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepo.GetBySlugAsync(slug, cancellationToken);
        if (category == null)
            throw new NotFoundException(nameof(Category), slug);

        return MapToDto(category);
    }

    public async Task<CategoryDto> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? GenerateSlug(request.Name)
            : GenerateSlug(request.Slug);

        if (await _context.Categories.AnyAsync(c => c.Slug == slug, cancellationToken))
        {
            slug = $"{slug}-{Guid.NewGuid().ToString()[..6]}";
        }

        var category = new Category
        {
            Name = request.Name.Trim(),
            Slug = slug,
            Description = request.Description,
            Icon = request.Icon,
            ImageUrl = request.ImageUrl,
            IsActive = request.IsActive,
            DisplayOrder = request.DisplayOrder,
            ParentCategoryId = request.ParentCategoryId
        };

        await _categoryRepo.AddAsync(category, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(category);
    }

    public async Task<CategoryDto> UpdateCategoryAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepo.GetByIdAsync(id, cancellationToken);
        if (category == null)
            throw new NotFoundException(nameof(Category), id);

        category.Name = request.Name.Trim();
        if (!string.IsNullOrWhiteSpace(request.Slug))
            category.Slug = GenerateSlug(request.Slug);
        category.Description = request.Description;
        category.Icon = request.Icon;
        category.ImageUrl = request.ImageUrl;
        category.IsActive = request.IsActive;
        category.DisplayOrder = request.DisplayOrder;
        category.ParentCategoryId = request.ParentCategoryId;

        await _categoryRepo.UpdateAsync(category, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(category);
    }

    public async Task DeleteCategoryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepo.GetByIdAsync(id, cancellationToken);
        if (category == null)
            throw new NotFoundException(nameof(Category), id);

        var hasChildren = await _context.Categories.AnyAsync(c => c.ParentCategoryId == id, cancellationToken);
        if (hasChildren)
            throw new BadRequestException("Cannot delete category with subcategories.");

        var hasAds = await _context.Advertisements.AnyAsync(a => a.CategoryId == id, cancellationToken);
        if (hasAds)
            throw new BadRequestException("Cannot delete category with associated advertisements.");

        await _categoryRepo.DeleteAsync(category, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    private static CategoryDto MapToDto(Category c)
    {
        return new CategoryDto
        {
            Id = c.Id,
            Name = c.Name,
            Slug = c.Slug,
            Description = c.Description,
            Icon = c.Icon,
            ImageUrl = c.ImageUrl,
            IsActive = c.IsActive,
            DisplayOrder = c.DisplayOrder,
            ParentCategoryId = c.ParentCategoryId,
            SubCategories = c.SubCategories?.Select(MapToDto).ToList() ?? new List<CategoryDto>(),
            Skills = c.Skills?.Select(s => new SkillDto
            {
                Id = s.Id,
                Name = s.Name,
                Slug = s.Slug,
                CategoryId = s.CategoryId,
                Description = s.Description,
                IsActive = s.IsActive
            }).ToList() ?? new List<SkillDto>()
        };
    }

    private static string GenerateSlug(string text)
    {
        return text.Trim().ToLower().Replace(" ", "-").Replace("&", "and").Replace("/", "-");
    }
}

public class SkillService : ISkillService
{
    private readonly ISkillRepository _skillRepo;
    private readonly ApplicationDbContext _context;

    public SkillService(ISkillRepository skillRepo, ApplicationDbContext context)
    {
        _skillRepo = skillRepo;
        _context = context;
    }

    public async Task<List<SkillDto>> GetAllSkillsAsync(Guid? categoryId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.Skills.Include(s => s.Category).AsQueryable();
        if (categoryId.HasValue)
            query = query.Where(s => s.CategoryId == categoryId.Value);

        var skills = await query.OrderBy(s => s.Name).ToListAsync(cancellationToken);
        return skills.Select(MapToDto).ToList();
    }

    public async Task<SkillDto> GetSkillByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var skill = await _context.Skills.Include(s => s.Category).FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (skill == null)
            throw new NotFoundException(nameof(Skill), id);

        return MapToDto(skill);
    }

    public async Task<List<SkillDto>> SearchSkillsAsync(string searchTerm, CancellationToken cancellationToken = default)
    {
        var skills = await _skillRepo.SearchSkillsAsync(searchTerm, cancellationToken);
        return skills.Select(MapToDto).ToList();
    }

    public async Task<SkillDto> CreateSkillAsync(CreateSkillRequest request, CancellationToken cancellationToken = default)
    {
        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? request.Name.Trim().ToLower().Replace(" ", "-")
            : request.Slug.Trim().ToLower().Replace(" ", "-");

        if (await _context.Skills.AnyAsync(s => s.Slug == slug, cancellationToken))
            slug = $"{slug}-{Guid.NewGuid().ToString()[..6]}";

        var skill = new Skill
        {
            Name = request.Name.Trim(),
            Slug = slug,
            CategoryId = request.CategoryId,
            Description = request.Description,
            IsActive = request.IsActive
        };

        await _skillRepo.AddAsync(skill, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var loaded = await _context.Skills.Include(s => s.Category).FirstOrDefaultAsync(s => s.Id == skill.Id, cancellationToken);
        return MapToDto(loaded ?? skill);
    }

    public async Task<SkillDto> UpdateSkillAsync(Guid id, UpdateSkillRequest request, CancellationToken cancellationToken = default)
    {
        var skill = await _context.Skills.Include(s => s.Category).FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (skill == null)
            throw new NotFoundException(nameof(Skill), id);

        skill.Name = request.Name.Trim();
        if (!string.IsNullOrWhiteSpace(request.Slug))
            skill.Slug = request.Slug.Trim().ToLower().Replace(" ", "-");
        skill.CategoryId = request.CategoryId;
        skill.Description = request.Description;
        skill.IsActive = request.IsActive;

        await _context.SaveChangesAsync(cancellationToken);
        return MapToDto(skill);
    }

    public async Task DeleteSkillAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var skill = await _skillRepo.GetByIdAsync(id, cancellationToken);
        if (skill == null)
            throw new NotFoundException(nameof(Skill), id);

        await _skillRepo.DeleteAsync(skill, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    private static SkillDto MapToDto(Skill s)
    {
        return new SkillDto
        {
            Id = s.Id,
            Name = s.Name,
            Slug = s.Slug,
            CategoryId = s.CategoryId,
            CategoryName = s.Category?.Name,
            Description = s.Description,
            IsActive = s.IsActive
        };
    }
}

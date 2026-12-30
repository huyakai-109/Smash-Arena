using SmashArena.BusinessLogic.Cache;
using SmashArena.BusinessLogic.Dtos.Base;
using SmashArena.BusinessLogic.Dtos.Examples;
using SmashArena.BusinessLogic.Dtos.Storage;
using SmashArena.BusinessLogic.Storage;
using SmashArena.Common.Constants;
using SmashArena.Common.Constants.Messages;
using SmashArena.Common.Helpers;
using SmashArena.DataAccess.Entities;
using SmashArena.Repositories.UoW;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace SmashArena.BusinessLogic.Services
{
    // The reference service: every feature service follows this shape.
    // - Business failures return an error code from <Feature>ControllerMS (empty = success);
    //   exceptions are for the unexpected and are caught by the controller.
    // - Validate everything, then mutate, then one SaveChanges.
    // - Read with projections (Select) to DTOs; never return entities.
    public interface IExampleService
    {
        Task<(string ErrorCode, Pagination<ExampleDto>? Page)> Search(ExampleSearchDto search, CancellationToken cancellationToken);

        Task<(string ErrorCode, ExampleDto? Example)> Get(long id, CancellationToken cancellationToken);

        Task<(string ErrorCode, ExampleDto? Example)> Create(ExampleSaveReqDto request);

        Task<(string ErrorCode, ExampleDto? Example)> Update(long id, ExampleSaveReqDto request);

        Task<string> Delete(long id);

        Task<(string ErrorCode, ExampleDto? Example)> UploadAttachment(long id, IFormFile file);

        Task<byte[]> ExportExcel(ExampleSearchDto search, CancellationToken cancellationToken);
    }

    public class ExampleService(
        IUnitOfWork unitOfWork,
        ICacheManager cacheManager,
        IStorageService storageService) : IExampleService
    {
        // Allow-list of sortable columns: a sort column from a request is never
        // passed to the query unchecked.
        private static readonly string[] SortableColumns =
            [nameof(Example.Id), nameof(Example.Name), nameof(Example.IsActive), nameof(Example.CreatedAt), nameof(Example.UpdatedAt)];

        public async Task<(string ErrorCode, Pagination<ExampleDto>? Page)> Search(ExampleSearchDto search, CancellationToken cancellationToken)
        {
            if (!string.IsNullOrEmpty(search.SortColumn)
                && !SortableColumns.Contains(search.SortColumn, StringComparer.OrdinalIgnoreCase))
            {
                return (ExampleControllerMS.GetList.InvalidSortColumn, null);
            }

            var query = await Filter(search);
            var page = await Pagination<ExampleDto>.CreateAsync(Project(query), search.PageNumber, search.PageSize, cancellationToken);
            return (string.Empty, page);
        }

        public async Task<(string ErrorCode, ExampleDto? Example)> Get(long id, CancellationToken cancellationToken)
        {
            var cacheKey = CacheConstants.Keys.Example(id);
            var cached = await cacheManager.GetCachedData<ExampleDto>(cacheKey);
            if (cached != null)
            {
                return (string.Empty, cached);
            }

            var query = await unitOfWork.GetRepository<Example>().QueryCondition(e => e.Id == id);
            var example = await Project(query).SingleOrDefaultAsync(cancellationToken);
            if (example == null)
            {
                return (ExampleControllerMS.Get.NotFound, null);
            }

            await cacheManager.SetCachedData(cacheKey, example, CacheConstants.Durations.Short);
            return (string.Empty, example);
        }

        public async Task<(string ErrorCode, ExampleDto? Example)> Create(ExampleSaveReqDto request)
        {
            if (await NameTaken(request.Name, excludingId: null))
            {
                return (ExampleControllerMS.Create.NameTaken, null);
            }

            var entity = new Example
            {
                Name = request.Name,
                Description = request.Description,
                IsActive = request.IsActive,
                Version = Guid.NewGuid(),
            };

            await unitOfWork.GetRepository<Example>().Add(entity);
            await unitOfWork.SaveChanges();

            return (string.Empty, ToDto(entity));
        }

        public async Task<(string ErrorCode, ExampleDto? Example)> Update(long id, ExampleSaveReqDto request)
        {
            var entity = await unitOfWork.GetRepository<Example>().FindById(id);
            if (entity == null)
            {
                return (ExampleControllerMS.Update.NotFound, null);
            }

            if (request.Version.HasValue && request.Version.Value != entity.Version)
            {
                return (ExampleControllerMS.Update.Conflict, null);
            }

            if (await NameTaken(request.Name, excludingId: id))
            {
                return (ExampleControllerMS.Update.NameTaken, null);
            }

            entity.Name = request.Name;
            entity.Description = request.Description;
            entity.IsActive = request.IsActive;
            entity.Version = Guid.NewGuid();

            try
            {
                await unitOfWork.SaveChanges();
            }
            catch (DbUpdateConcurrencyException)
            {
                return (ExampleControllerMS.Update.Conflict, null);
            }

            await cacheManager.RemoveCacheData(CacheConstants.Keys.Example(id));
            return (string.Empty, ToDto(entity));
        }

        // Soft delete: UnitOfWork turns Remove into IsDeleted = true.
        public async Task<string> Delete(long id)
        {
            var entity = await unitOfWork.GetRepository<Example>().FindById(id);
            if (entity == null)
            {
                return ExampleControllerMS.Delete.NotFound;
            }

            await unitOfWork.GetRepository<Example>().Delete(entity);
            await unitOfWork.SaveChanges();
            await cacheManager.RemoveCacheData(CacheConstants.Keys.Example(id));

            return string.Empty;
        }

        public async Task<(string ErrorCode, ExampleDto? Example)> UploadAttachment(long id, IFormFile file)
        {
            var entity = await unitOfWork.GetRepository<Example>().FindById(id);
            if (entity == null)
            {
                return (ExampleControllerMS.Get.NotFound, null);
            }

            var (uploaded, fileName) = await storageService.Upload(new UploadFileReqDto { File = file });
            if (!uploaded)
            {
                return (ExampleControllerMS.Upload.Failed, null);
            }

            var oldFile = entity.AttachmentFileName;
            entity.AttachmentFileName = fileName;
            entity.Version = Guid.NewGuid();
            await unitOfWork.SaveChanges();

            if (!string.IsNullOrEmpty(oldFile))
            {
                await storageService.Remove(oldFile);
            }

            await cacheManager.RemoveCacheData(CacheConstants.Keys.Example(id));
            return (string.Empty, ToDto(entity));
        }

        public async Task<byte[]> ExportExcel(ExampleSearchDto search, CancellationToken cancellationToken)
        {
            var query = await Filter(search);
            var rows = await Project(query).Take(GlobalConstants.Export.MaxRows).ToListAsync(cancellationToken);

            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Examples");
            string[] headers = ["Id", "Name", "Description", "Active", "Created at (UTC)"];
            for (var col = 0; col < headers.Length; col++)
            {
                sheet.Cell(1, col + 1).Value = headers[col];
            }

            for (var i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                sheet.Cell(i + 2, 1).Value = r.Id;
                sheet.Cell(i + 2, 2).Value = r.Name;
                sheet.Cell(i + 2, 3).Value = r.Description;
                sheet.Cell(i + 2, 4).Value = r.IsActive;
                sheet.Cell(i + 2, 5).Value = r.CreatedAt.UtcDateTime;
            }

            sheet.Row(1).Style.Font.Bold = true;
            sheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private async Task<IQueryable<Example>> Filter(ExampleSearchDto search)
        {
            var query = await unitOfWork.GetRepository<Example>().QueryAll();

            if (!string.IsNullOrWhiteSpace(search.Keyword))
            {
                var keyword = search.Keyword.Trim();
                query = query.Where(e => e.Name.Contains(keyword) || (e.Description != null && e.Description.Contains(keyword)));
            }

            if (search.IsActive.HasValue)
            {
                query = query.Where(e => e.IsActive == search.IsActive.Value);
            }

            return string.IsNullOrEmpty(search.SortColumn)
                ? query.OrderByDescending(e => e.Id)
                : query.ApplySorting(search.SortColumn, search.Ascending);
        }

        private Task<bool> NameTaken(string name, long? excludingId) =>
            unitOfWork.GetRepository<Example>().Any(e => e.Name == name && (excludingId == null || e.Id != excludingId));

        private static IQueryable<ExampleDto> Project(IQueryable<Example> query) => query.Select(e => new ExampleDto
        {
            Id = e.Id,
            Name = e.Name,
            Description = e.Description,
            IsActive = e.IsActive,
            AttachmentUrl = e.AttachmentFileName,
            Version = e.Version,
            CreatedAt = e.CreatedAt,
            UpdatedAt = e.UpdatedAt,
        });

        private static ExampleDto ToDto(Example e) => new()
        {
            Id = e.Id,
            Name = e.Name,
            Description = e.Description,
            IsActive = e.IsActive,
            AttachmentUrl = e.AttachmentFileName,
            Version = e.Version,
            CreatedAt = e.CreatedAt,
            UpdatedAt = e.UpdatedAt,
        };
    }
}

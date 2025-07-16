using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Services.Repositories;

public class ValidationStepRepository : IValidationStepRepository
{
    private readonly ApplicationDbContext _applicationDbContext;

    public ValidationStepRepository(ApplicationDbContext applicationDbContext)
    {
        _applicationDbContext = applicationDbContext;
    }


    public Task<List<ValidationStep>> GetValidationStepsByValidationJobId(int jobId)
    {
        return _applicationDbContext
            .ValidationSteps
            .Where(x => x.ValidationJobId == jobId)
            .OrderBy(x => x.StepOrder)
            .Include(x => x.ValidationStepFiles)
            .Include(x => x.Activities)
            .ToListAsync();
    }

    public async Task<bool> BulkInsertValidationSteps(ValidationStep[] validationSteps)
    {
        foreach (var validationStep in validationSteps)
        {
            _applicationDbContext.ValidationSteps.Add(validationStep);
        }
        await _applicationDbContext.SaveChangesAsync();

        return true;
    }

    public async Task<ValidationStep> UpdateValidationStepStatus(int id, Status status)
    {
        var existingValidationStep = await _applicationDbContext.ValidationSteps.FirstOrDefaultAsync(p => p.ValidationStepId == id);
        if (existingValidationStep == null)
        {
            throw new EntityNotFoundException(id.ToString());
        }

        existingValidationStep.Status = status;
        _applicationDbContext.ValidationSteps.Update(existingValidationStep);
        await _applicationDbContext.SaveChangesAsync();

        return existingValidationStep;
    }

    public async Task<ValidationStep> GetValidationStepById(int validationStepId)
    {
        var step = await _applicationDbContext.ValidationSteps
            .Include(x => x.ValidationStepFiles)
            .ThenInclude(x => x.File)
            .FirstOrDefaultAsync(p => p.ValidationStepId == validationStepId);
        if (step == null)
        {
            throw new EntityNotFoundException(validationStepId.ToString());
        }
        return step;
    }
}

using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Core.ServiceData;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;

namespace EEA.CLMS.VSE.Services;

public class BoundaryDatasetService : IBoundaryDatasetService
{
    private readonly IBoundaryRepository _boundaryRepository;

    public BoundaryDatasetService(IBoundaryRepository boundaryRepository)
    {
        _boundaryRepository = boundaryRepository;
    }

    public async Task<BoundaryDatasetDisplay[]> GetDisplayBoundaryDatasets()
    {
        var boundaryDatasets = await _boundaryRepository.GetAllBoundaries();

        var displayBoundaryDatasets = new List<BoundaryDatasetDisplay>();

        foreach (var dataset in boundaryDatasets)
        {
            bool isAssociatedWithProductLayer = await _boundaryRepository.IsAssociatedWithProductLayer(dataset.BoundaryId);

            var displayBoundaryDataset = new BoundaryDatasetDisplay
            {
                Id = dataset.BoundaryId,
                VseFileId = dataset.VseFileId,
                DisplayName = dataset.Name,
                Actions = new List<ActionType> { ActionType.Download }
            };

            // We only allow a boundary to be deleted if it has no associated Product layer
            if (!isAssociatedWithProductLayer)
            {
                displayBoundaryDataset.Actions.Add(ActionType.Delete);
            }

            displayBoundaryDatasets.Add(displayBoundaryDataset);
        }

        return displayBoundaryDatasets.ToArray();
    }

    public async Task<int> CreateNewBoundaryDataset(BoundaryDatasetInputModel boundaryInputModel)
    {
        // Check if the boundary name already exists
        if (await _boundaryRepository.NameExists(boundaryInputModel.Name))
        {
            throw new Exception($"A boundary with the name '{boundaryInputModel.Name}' already exists, boundary upload failed.");
        }

        var boundary = new Boundary
        {
            Name = boundaryInputModel.Name,
            VseFileId = boundaryInputModel.VseFileId
        };

        var createdBoundary = await _boundaryRepository.Create(boundary);
        return createdBoundary.BoundaryId;
    }

    public async Task<int> DeleteBoundaryDataset(int boundaryDatasetId)
    {
        bool success = await _boundaryRepository.DeleteById(boundaryDatasetId);
        if (!success)
        {
            throw new HttpRequestException($"Failed to find boundary dataset with ID {boundaryDatasetId}");
        }
        return boundaryDatasetId;
    }
}

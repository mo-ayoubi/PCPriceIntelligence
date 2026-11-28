using Microsoft.AspNetCore.Components;
using System.Security.Claims;
using Domain.Entities;
using Microsoft.AspNetCore.Components.Authorization;
using web.Services;

namespace web.Components.Pages
{
    public partial class MyBuilds
    {
        [Inject] private ILogger<MyBuilds> Logger { get; set; } = default!;

        private List<PCBuild> builds = new();
        private bool isLoading = true;
        private bool showDeleteConfirm = false;
        private bool isDeleting = false;
        private PCBuild? buildToDelete;
        private string? userId;

        protected override async Task OnInitializedAsync()
        {
            var authState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
            userId = authState.User.FindFirstValue(ClaimTypes.NameIdentifier);

            await LoadBuilds();
        }

        private async Task LoadBuilds()
        {
            isLoading = true;
            try
            {
                if (!string.IsNullOrEmpty(userId))
                {
                    builds = await BuildService.GetUserBuildsAsync(userId);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error loading builds");
            }
            finally
            {
                isLoading = false;
            }
        }

        private void ViewBuild(int buildId)
        {
            Navigation.NavigateTo($"/build/{buildId}");
        }

        private void ConfirmDelete(PCBuild build)
        {
            buildToDelete = build;
            showDeleteConfirm = true;
        }

        private void CancelDelete()
        {
            buildToDelete = null;
            showDeleteConfirm = false;
        }

        private async Task DeleteBuild()
        {
            if (buildToDelete == null || userId == null) return;

            isDeleting = true;
            try
            {
                await BuildService.DeleteBuildAsync(buildToDelete.Id, userId);
                builds.Remove(buildToDelete);
                CancelDelete();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error deleting build {BuildId}", buildToDelete.Id);
            }
            finally
            {
                isDeleting = false;
            }
        }
    }
}
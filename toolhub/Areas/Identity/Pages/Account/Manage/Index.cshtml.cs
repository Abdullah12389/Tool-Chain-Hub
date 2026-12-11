// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using toolhub.Data;

namespace toolhub.Areas.Identity.Pages.Account.Manage
{
    public class IndexModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IWorkflowRepository _workflowRepository;
        private readonly IToolRepository _toolRepository;
        private readonly IIssueRepository _issueRepository;
        private readonly IWorkflowUpvoteRepository _workflowUpvoteRepository;
        private readonly IToolUpvoteRepository _toolUpvoteRepository;

        public IndexModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IWorkflowRepository workflowRepository,
            IToolRepository toolRepository,
            IIssueRepository issueRepository,
            IWorkflowUpvoteRepository workflowUpvoteRepository,
            IToolUpvoteRepository toolUpvoteRepository)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _workflowRepository = workflowRepository;
            _toolRepository = toolRepository;
            _issueRepository = issueRepository;
            _workflowUpvoteRepository = workflowUpvoteRepository;
            _toolUpvoteRepository = toolUpvoteRepository;
        }

        [TempData]
        public string StatusMessage { get; set; }

        [BindProperty(SupportsGet = true)]
        public string SearchTerm { get; set; }

        [BindProperty]
        public InputModel Input { get; set; }

        public IEnumerable<Workflow> MyWorkflows { get; set; } = Enumerable.Empty<Workflow>();
        public IEnumerable<Tool> MyTools { get; set; } = Enumerable.Empty<Tool>();
        public IEnumerable<IssueViewModel> MyIssues { get; set; } = Enumerable.Empty<IssueViewModel>();

        public int WorkflowsPostedCount { get; set; }
        public int UpvotesReceivedCount { get; set; }
        public int UpvotesGivenCount { get; set; }

        public class InputModel
        {
            [Required]
            [StringLength(50, MinimumLength = 3)]
            [Display(Name = "Username")]
            public string Username { get; set; }

            [StringLength(500)]
            [Display(Name = "Bio")]
            public string Bio { get; set; }

            [Url]
            [StringLength(300)]
            [Display(Name = "GitHub Profile URL")]
            public string GithubProfileUrl { get; set; }

            [Phone]
            [Display(Name = "Phone number")]
            public string PhoneNumber { get; set; }
        }

        private async Task LoadAsync(ApplicationUser user)
        {
            var userName = await _userManager.GetUserNameAsync(user);
            var phoneNumber = await _userManager.GetPhoneNumberAsync(user);

            Input = new InputModel
            {
                Username = userName,
                Bio = user.Bio,
                GithubProfileUrl = user.GithubProfileUrl,
                PhoneNumber = phoneNumber
            };

            var userId = user.Id;
            var allMyWorkflows = await _workflowRepository.GetByUserIdAsync(userId, null);
            WorkflowsPostedCount = allMyWorkflows.Count();

            MyWorkflows = string.IsNullOrWhiteSpace(SearchTerm)
                ? allMyWorkflows
                : await _workflowRepository.GetByUserIdAsync(userId, SearchTerm);

            MyTools = await _toolRepository.GetByUserIdAsync(userId, SearchTerm);
            MyIssues = await _issueRepository.GetByUserIdAsync(userId, SearchTerm);

            var wfReceived = await _workflowUpvoteRepository.GetUpvotesReceivedCountAsync(userId);
            var toolReceived = await _toolUpvoteRepository.GetUpvotesReceivedCountAsync(userId);
            UpvotesReceivedCount = wfReceived + toolReceived;

            var wfGiven = await _workflowUpvoteRepository.GetUpvotesGivenCountAsync(userId);
            var toolGiven = await _toolUpvoteRepository.GetUpvotesGivenCountAsync(userId);
            UpvotesGivenCount = wfGiven + toolGiven;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
            }

            await LoadAsync(user);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
            }

            if (!ModelState.IsValid)
            {
                await LoadAsync(user);
                return Page();
            }

            var currentUserName = await _userManager.GetUserNameAsync(user);
            if (!string.Equals(Input.Username, currentUserName, StringComparison.Ordinal))
            {
                var setUsernameResult = await _userManager.SetUserNameAsync(user, Input.Username);
                if (!setUsernameResult.Succeeded)
                {
                    foreach (var err in setUsernameResult.Errors)
                    {
                        ModelState.AddModelError("Input.Username", err.Description);
                    }
                    await LoadAsync(user);
                    return Page();
                }
            }

            var phoneNumber = await _userManager.GetPhoneNumberAsync(user);
            if (Input.PhoneNumber != phoneNumber)
            {
                var setPhoneResult = await _userManager.SetPhoneNumberAsync(user, Input.PhoneNumber);
                if (!setPhoneResult.Succeeded)
                {
                    StatusMessage = "Unexpected error when trying to set phone number.";
                    return RedirectToPage();
                }
            }

            user.Bio = Input.Bio;
            user.GithubProfileUrl = Input.GithubProfileUrl;
            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                StatusMessage = "Unexpected error when updating profile details.";
                return RedirectToPage();
            }

            await _signInManager.RefreshSignInAsync(user);
            StatusMessage = "Your profile has been updated";
            return RedirectToPage();
        }
    }
}

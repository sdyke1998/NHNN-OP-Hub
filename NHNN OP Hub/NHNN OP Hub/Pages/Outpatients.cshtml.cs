using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.IdentityModel.Tokens;
using NHNN_OP_Hub.Data;
using NHNN_OP_Hub.Models;

namespace NHNN_OP_Hub.Pages
{
    public static class VerifyPackages
    {
        public static bool IsPatientPackageValid(PatientPackage patientPackage, out string message)
        {
            bool output = true;
            message = "";

            if (patientPackage == null)
            {
                message = "Package is null";
                return false;
            }
            if (patientPackage.MRN.Length != 8)
            {
                message += "The MRN is missing digits!\n";
                output &= false;
            }
            if(patientPackage.DateDispensed.Day < DateTime.Now.Day)
            {
                message += "The date of dispensing cannot be before today!\n";
                output &= false;
            }
            if(patientPackage.RxCost < 0)
            {
                message += "The cost of the prescription cannot be less than zero!\n";
                output &= false;
            }
            if(patientPackage.ReciptNumber is not null)
            {
                if(patientPackage.ReciptNumber < 100 || patientPackage.ReciptNumber > 999)
                {
                    message += "Recipt number is not within a suitable range!\n";
                    output &= false;
                }
            }
            return output;
        }
        public static bool IsPostingPackageValid(PostingPackage postingPackage, out string message)
        {
            bool output = IsPatientPackageValid(postingPackage, out message);
            if (!output) return false;

            int trackingNumLength = postingPackage.TrackingNumber.Length;

            if(trackingNumLength < 9 || trackingNumLength > 27) //This is RM's standard length but we only use SE or NZ prefixed packages which are all the same length
            {
                message += "The tracking number is the wrong length!\n";
                output &= false;
            }
            if (postingPackage.TrackingNumber[0] != 'G' || postingPackage.TrackingNumber[1] != 'N')
            {
                message += "The tracking number must start with 'NZ' or 'GB'\n";
                output &= false;
            }
            if(postingPackage.TrackingNumber.Substring(trackingNumLength - 2, trackingNumLength) != "GB")
            {
                message += "Invalid tracking number. The tracking number must end with 'GB'\n";
                output &= false;
            }
            return output;
        }
        public static bool IsOutpatientPackageValid(OutpatientPackage outpatientPackage, out string message)
        {
            bool output = IsPatientPackageValid(outpatientPackage, out message);
            if (!output) return false;

            if(outpatientPackage.TicketNumber is not null)
            {
                if(outpatientPackage.TicketNumber < 1 && outpatientPackage.TicketNumber > 999)
                {
                    message += "The ticket number must be between 1 and 999 (inclusive)!\n";
                    output &= false;
                }
            }
            return output;
        }
    }

    [Authorize]
    public class OutpatientsModel : PageModel
    {
        private PatientPackageDbContext dbContext;
        public List<OutpatientPackage> PackagesToDisplay;
        public string AddPatientErrorMessage;
        public string SearchPatientErrorMessage;
        public OutpatientsModel(PatientPackageDbContext _dbContext)
        {
            this.dbContext = _dbContext;
        }

        /*
         * Variables for search box below
         */

        [BindProperty]
        public string? ByName { get; set; }
        [BindProperty]
        public string? ByMRN { get; set; }
        [BindProperty]
        public DateOnly? ByDate { get; set; }

        /*
         * The following are variable used to add a new patient to the outpatient package record
         */
        [BindProperty]
        public string ptName { get; set; }
        [BindProperty]
        public string MRN { get; set; }
        [BindProperty]
        public int? ticketNum { get; set; } = null;
        [BindProperty]
        public bool isPaying { get; set; } = false;
        [BindProperty]
        public bool isPrivate { get; set; } = false;
        [BindProperty]
        public decimal rxCost { get; set; } = 0; //Nullable type is not necessary since: pt not paying <=> they've spent £0 on the rx
        [BindProperty]
        public int? reciptNum { get; set; } = null;
        [BindProperty]
        public bool hasCollected { get; set; }
        [BindProperty]
        public DateOnly collectionDate { get; set; } = DateOnly.FromDateTime(DateTime.Now.AddDays(7));

        public void ShowRecentPatients(int days_ago = 7)
        {
            PackagesToDisplay = dbContext.PatientPackages.OfType<OutpatientPackage>()
                .Where(op => op.IsDeleted == false)
                .Where(op => op.DateDispensed >= DateTime.Now.AddDays(-7))
                .OrderBy(op => op.DateDispensed).ToList<OutpatientPackage>();
        }

        //On start-up, display all records added within the last 24hrs
        public void OnGet()
        {
            ShowRecentPatients();
        }

        public async Task<IActionResult> OnPostSearchAsync()
        {
            SearchPatientErrorMessage = "";

            IQueryable<OutpatientPackage> op_pkg = dbContext.PatientPackages.OfType<OutpatientPackage>().Where(p => p.IsDeleted == false);

            if(ByDate is not null)
            {
                DateTime searchByDate = ByDate.Value.ToDateTime(TimeOnly.MinValue);
                op_pkg = op_pkg.Where(op => op.DateDispensed.Date == searchByDate);
            }  

            if (ByMRN is not null)
                op_pkg = op_pkg.Where(op => op.MRN == ByMRN);

            if (ByName is not null)
                op_pkg = op_pkg.Where(op => op.Name == ByName);

            PackagesToDisplay = op_pkg
                .OrderBy(op => op.DateDispensed).ToList<OutpatientPackage>();

            if (PackagesToDisplay.Count == 0) SearchPatientErrorMessage = "No patients were found.";

            return Page();
        }

        public async Task<IActionResult> OnPostEnterAsync()
        {
            AddPatientErrorMessage = "";

            OutpatientPackage op_pkg = new OutpatientPackage
            {
                Name = ptName,
                MRN = this.MRN,
                DateDispensed = DateTime.Now,
                IsPaying = isPaying,
                IsPrivate = isPrivate,
                RxCost = rxCost,
                ReciptNumber = reciptNum,
                TicketNumber = ticketNum,
                CollectionDate = collectionDate,
                HasCollected = hasCollected,
                History = new PackageHistory()
            };

            op_pkg.History += PackageChange.Initial();

            try
            {
                this.dbContext.Add(op_pkg);
            }
            catch(Exception e)
            {
                AddPatientErrorMessage = "This patient could not be added.";
            }

            try
            {
                await this.dbContext.SaveChangesAsync();
            }
            catch(Exception e)
            {
                AddPatientErrorMessage = "Database error: changes could not be saved. Please retry.";
            }

            ShowRecentPatients();
            return Page();
        }
    }
}

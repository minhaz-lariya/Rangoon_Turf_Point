using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Mvc;
using MimeKit;
using Turf_Point.ApplicationContext;

namespace Turf_Point.Controllers
{
    public class AdminController : Controller
    {

        private readonly IEmailService _emailService;

        public AdminController(IEmailService emailService)
        {
            _emailService = emailService;
        }


        public async Task SendEmailAsync(string to, string subject, string htmlBody)
        {
            var message = new MimeMessage();

            message.From.Add(new MailboxAddress(
                "Rangoon Box Cricket",
                "rangoonturfcricket@bytecraze.in" // MUST match SMTP login
            ));

            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = htmlBody,
                TextBody = "A login attempt was detected on your account."
            };

            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync("mail.bytecraze.in", 587, SecureSocketOptions.StartTls);
            await client.AuthenticateAsync("rangoonturfcricket@bytecraze.in", "Rangoonwala@2026");
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }


        [HttpGet("Admin/Login")]
        public async Task<IActionResult> Login()
        {
            await SendEmailAsync(
                "sultanbasheri786@gmail.com",
                "New Booking Completed – Action Required", @"
                <p>Dear Rangoon Box Cricket Owner,</p>
                <p>We would like to inform you that a new booking has been successfully completed by a customer.</p>
                <p>Please log in to the portal to review the booking details and take any required action.</p>
                <br/>
                <p>Regards,<br/>
                Rangoon Box Cricket Team</p>");
            return View();
        }

        [HttpGet("Admin/Dashboard")]
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet("Admin/Time-Slots")]
        public IActionResult TimeSlots()
        {
            return View();
        }

        [HttpGet("Admin/Customers")]
        public IActionResult Customers()
        {
            return View();
        }

        [HttpGet("Admin/upcomming-bookings")]
        public IActionResult upcommingBookings()
        {
            return View();
        }

        [HttpGet("Admin/todays-bookings")]
        public IActionResult todaysBookings()
        {
            return View();
        }

        [HttpGet("Admin/complete-bookings")]
        public IActionResult completeBookings()
        {
            return View();
        }

        [HttpGet("Admin/bookings/details/{id}")]
        public IActionResult bookingDetails(int id)
        {
            ViewBag.bookingId = id;
            return View();
        }

        [HttpGet("Admin/Payments")]
        public IActionResult Payments()
        {
            return View();
        }

        [HttpGet("Admin/Todays/Available-Slots")]
        public IActionResult todaysAvailableSlotes()
        {
            return View();
        }

        [HttpGet("Admin/Available-Slots")]
        public IActionResult availableSlotes()
        {
            return View();
        }

        [HttpGet("Admin/Change-Password")]
        public IActionResult changePassword()
        {
            return View();
        }
    }
}

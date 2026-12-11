// Topic: Put QR codes on real-life PDF documents - a payment QR on an invoice, entrance and calendar codes on a ticket,
// a contact card on a letter and a verification link on every certificate page. Uses GroupDocs.Signature for .NET.
// All names, numbers and addresses in this sample are fictional.

using System.Drawing;
using GroupDocs.Signature;
using GroupDocs.Signature.Domain;
using GroupDocs.Signature.Domain.Extensions;
using GroupDocs.Signature.Options;

namespace Demo.QrCodesOnPdf;

internal static class Program
{
    private const string DocsFolder = "documents";
    private const string ResultFolder = "Result";

    private static readonly Color BrandBlue = Color.FromArgb(31, 78, 121);
    private static readonly Color BrandLight = Color.FromArgb(234, 241, 248);

    private const string CertificateUrl = "https://verify.example.org/c/BA-2026-55812";

    private static int Main()
    {
        Directory.CreateDirectory(ResultFolder);
        ApplyLicense();

        string invoice = Path.Combine(DocsFolder, "invoice.pdf");
        string ticket = Path.Combine(DocsFolder, "event-ticket.pdf");
        string letter = Path.Combine(DocsFolder, "business-letter.pdf");
        string certificate = Path.Combine(DocsFolder, "certificate.pdf");
        string logo = Path.Combine(DocsFolder, "logo.png");

        foreach (string file in new[] { invoice, ticket, letter, certificate, logo })
        {
            if (!File.Exists(file))
            {
                Console.Error.WriteLine($"Missing input: {Path.GetFullPath(file)}");
                return 1;
            }
        }

        string signedInvoice = Path.Combine(ResultFolder, "invoice-with-payment-qr.pdf");
        string signedTicket = Path.Combine(ResultFolder, "event-ticket-with-qr-codes.pdf");
        string signedLetter = Path.Combine(ResultFolder, "business-letter-with-contact-qr.pdf");
        string signedCertificate = Path.Combine(ResultFolder, "certificate-with-verification-qr.pdf");

        Report("Invoice: SEPA payment QR", AddPaymentQrToInvoice(invoice, signedInvoice), signedInvoice);
        Report("Ticket: entrance QR, calendar QR, Aztec stub", AddTicketQrCodes(ticket, signedTicket), signedTicket);
        Report("Letter: vCard QR with logo", AddContactQrToLetter(letter, logo, signedLetter), signedLetter);
        Report("Certificate: verification QR on all pages", AddVerificationQrToAllPages(certificate, signedCertificate), signedCertificate);

        Console.WriteLine();
        bool paymentOk = ReadPaymentQr(signedInvoice);
        int verifyFound = ReadVerificationQr(signedCertificate);

        return paymentOk && verifyFound > 0 ? 0 : 2;
    }

    private static void ApplyLicense()
    {
        // Point this at your .lic file to remove evaluation limits.
        // Get a free temporary licence: https://purchase.groupdocs.com/temporary-license
        const string licensePath = "REPLACE_WITH_YOUR_LICENSE_PATH";
        if (File.Exists(licensePath))
        {
            new License().SetLicense(licensePath);
            Console.WriteLine("[license] applied");
        }
        else
        {
            Console.WriteLine("[license] no licence set - running in evaluation mode");
        }
    }

    private static void Report(string caseName, int count, string output)
    {
        Console.WriteLine($"{caseName}: {count} code(s) -> {output}");
    }

    /// <summary>
    /// Adds a SEPA payment QR code (EPC "GiroCode") to the payment box of an invoice.
    /// </summary>
    /// <remarks>
    /// The QR content is built from an <see cref="EPC"/> object, not from a hand-written string: GroupDocs.Signature
    /// encodes the beneficiary, IBAN, BIC, amount and payment reference in the format that banking apps read.
    /// The code is placed with absolute <c>Left</c>/<c>Top</c> values inside the empty right part of the payment box.
    /// </remarks>
    private static int AddPaymentQrToInvoice(string sourcePath, string outputPath)
    {
        using var signature = new Signature(sourcePath);

        var payment = new EPC
        {
            Name = "Bluefield Office Supplies GmbH",
            IBAN = "DE50000000000123456789",
            BIC = "EXMPDEFFXXX",
            Amount = 1284.50,
            Remittance = "INV-2026-10457",
            Information = "Invoice INV-2026-10457, customer C-30871"
        };

        var options = new QrCodeSignOptions
        {
            EncodeType = QrCodeTypes.QR,
            Data = payment,
            Left = 420,
            Top = 672,
            Width = 100,
            Height = 100
        };

        return signature.Sign(outputPath, options).Succeeded.Count;
    }

    /// <summary>
    /// Adds three codes to an event ticket: a large branded entrance QR, a small "add to calendar" QR and a rotated Aztec code on the stub.
    /// </summary>
    /// <remarks>
    /// Shows styling options: <c>ForeColor</c>, a light <see cref="Background"/>, a solid <see cref="Border"/> and
    /// <c>InnerMargins</c> (quiet zone) for the entrance code. The calendar code is built from an <see cref="Event"/>
    /// object, so a phone camera offers to save the event. The stub uses <see cref="QrCodeTypes.Aztec"/> turned
    /// 90 degrees with <c>RotationAngle</c>. All three options go to one <c>Sign</c> call.
    /// </remarks>
    private static int AddTicketQrCodes(string sourcePath, string outputPath)
    {
        using var signature = new Signature(sourcePath);

        var entrance = new QrCodeSignOptions("TICKET:HLDC26-A7K3-0198;PASS:FULL-2D;SEAT:F21", QrCodeTypes.QR)
        {
            Left = 292,
            Top = 140,
            Width = 108,
            Height = 108,
            ForeColor = BrandBlue,
            Background = new Background { Color = BrandLight },
            Border = new Border { Visible = true, Color = BrandBlue, Weight = 1.5, DashStyle = DashStyle.Solid },
            InnerMargins = new Padding(6)
        };

        var calendar = new QrCodeSignOptions
        {
            EncodeType = QrCodeTypes.QR,
            Data = new Event
            {
                Title = "Harbor Lights Developer Conference 2026",
                Location = "Silverbay Convention Hall, Hall C, Lakemoor",
                Description = "Full pass, row F seat 21 (fictional event)",
                StartDate = new DateTime(2026, 3, 14, 8, 30, 0),
                EndDate = new DateTime(2026, 3, 15, 18, 0, 0)
            },
            Left = 330,
            Top = 282,
            Width = 66,
            Height = 66
        };

        var stub = new QrCodeSignOptions("HLDC26-A7K3-0198-STUB", QrCodeTypes.Aztec)
        {
            Left = 450,
            Top = 200,
            Width = 82,
            Height = 82,
            RotationAngle = 90,
            Background = new Background { Color = Color.White },
            InnerMargins = new Padding(4)
        };

        var options = new List<SignOptions> { entrance, calendar, stub };
        return signature.Sign(outputPath, options).Succeeded.Count;
    }

    /// <summary>
    /// Adds a contact card QR code (vCard) with the company logo in the middle to the top right corner of a letter.
    /// </summary>
    /// <remarks>
    /// The content comes from a <see cref="VCard"/> object, so scanning it saves the sender as a phone contact.
    /// The logo is passed with <c>LogoStream</c>; the code is placed with <c>HorizontalAlignment</c>,
    /// <c>VerticalAlignment</c> and a <c>Margin</c> instead of absolute coordinates, so it stays in the corner on
    /// any page size.
    /// </remarks>
    private static int AddContactQrToLetter(string sourcePath, string logoPath, string outputPath)
    {
        using var signature = new Signature(sourcePath);
        using var logo = File.OpenRead(logoPath);

        var card = new VCard
        {
            FirstName = "Mira",
            LastName = "Kovalen",
            Company = "Bluefield Office Supplies GmbH",
            JobTitle = "Partnerships Manager",
            WorkPhone = "+1 555 0142",
            Email = "mira.kovalen@example.com",
            Url = "https://www.example.com",
            WorkAddress = new Address
            {
                Street = "Harbor Lane 17",
                City = "Lakemoor",
                ZIP = "48213",
                Country = "Freeland"
            }
        };

        var options = new QrCodeSignOptions
        {
            EncodeType = QrCodeTypes.QR,
            Data = card,
            LogoStream = logo,
            Width = 96,
            Height = 96,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Padding { Right = 40, Top = 96 }
        };

        return signature.Sign(outputPath, options).Succeeded.Count;
    }

    /// <summary>
    /// Adds the same verification link as a QR code to every page of a two-page certificate.
    /// </summary>
    /// <remarks>
    /// <c>AllPages = true</c> repeats one option on each page, so a reader can check any single page online.
    /// The code sits in the bottom left corner by alignment and margin, in the brand colour and slightly
    /// transparent so it does not dominate the certificate design.
    /// </remarks>
    private static int AddVerificationQrToAllPages(string sourcePath, string outputPath)
    {
        using var signature = new Signature(sourcePath);

        var options = new QrCodeSignOptions(CertificateUrl, QrCodeTypes.QR)
        {
            AllPages = true,
            Width = 80,
            Height = 80,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Padding { Left = 58, Bottom = 92 },
            ForeColor = BrandBlue,
            Transparency = 0.1
        };

        return signature.Sign(outputPath, options).Succeeded.Count;
    }

    /// <summary>
    /// Reads the payment QR code back from the signed invoice and prints the decoded payment data.
    /// </summary>
    /// <remarks>
    /// <c>Search</c> with <see cref="QrCodeSearchOptions"/> finds the code, and <c>GetData&lt;EPC&gt;()</c> turns its
    /// text back into an <see cref="EPC"/> object. This is how an accounts team can check an invoice before it is sent.
    /// Returns true when the IBAN and amount match.
    /// </remarks>
    private static bool ReadPaymentQr(string signedPath)
    {
        using var signature = new Signature(signedPath);

        var found = signature.Search<QrCodeSignature>(new QrCodeSearchOptions { AllPages = true });
        foreach (QrCodeSignature qr in found)
        {
            EPC? payment = qr.GetData<EPC>();
            if (payment == null)
            {
                continue;
            }

            Console.WriteLine($"Payment QR on page {qr.PageNumber}: {payment.Name}, IBAN {payment.IBAN}, " +
                              $"{payment.Amount:0.00} EUR, ref {payment.Remittance}");
            return payment.IBAN == "DE50000000000123456789" && Math.Abs(payment.Amount - 1284.50) < 0.001;
        }

        Console.WriteLine("Payment QR not found");
        return false;
    }

    /// <summary>
    /// Finds the verification QR codes in the signed certificate and prints the page and link of each.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="QrCodeSearchOptions"/> with <c>AllPages</c> and a <c>Contains</c> text match on the link.
    /// Returns the number of codes found; two are expected, one per page.
    /// </remarks>
    private static int ReadVerificationQr(string signedPath)
    {
        using var signature = new Signature(signedPath);

        var options = new QrCodeSearchOptions
        {
            AllPages = true,
            Text = "verify.example.org",
            MatchType = TextMatchType.Contains
        };

        var found = signature.Search<QrCodeSignature>(options);
        foreach (QrCodeSignature qr in found)
        {
            Console.WriteLine($"Verification QR on page {qr.PageNumber}: {qr.Text}");
        }

        return found.Count;
    }
}

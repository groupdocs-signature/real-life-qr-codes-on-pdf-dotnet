# QR Codes on Real-Life PDF Documents in .NET

[![Product Page](https://img.shields.io/badge/Product%20Page-2865E0?style=for-the-badge&logo=appveyor&logoColor=white)](https://products.groupdocs.com/signature/net/)
[![Docs](https://img.shields.io/badge/Docs-2865E0?style=for-the-badge&logo=Hugo&logoColor=white)](https://docs.groupdocs.com/signature/net/)
[![Blog](https://img.shields.io/badge/Blog-2865E0?style=for-the-badge&logo=WordPress&logoColor=white)](https://blog.groupdocs.com/categories/groupdocs.signature-product-family/)
[![Free Support](https://img.shields.io/badge/Free%20Support-2865E0?style=for-the-badge&logo=Discourse&logoColor=white)](https://forum.groupdocs.com/c/signature/13)
[![Temporary License](https://img.shields.io/badge/Temporary%20License-2865E0?style=for-the-badge&logo=rocket&logoColor=white)](https://purchase.groupdocs.com/temp-license/100124)

## Introduction

QR code signing is a GroupDocs.Signature capability for .NET that draws a QR code onto a page of
an existing document and, when asked, encodes structured data into it rather than plain text.
This repository applies it to four documents a business actually sends: an invoice gets a SEPA
payment code, an event ticket gets an entrance code with a calendar code and a rotated Aztec
stub, a letter gets a contact card with the company logo in the middle, and a two-page
certificate gets the same verification link on every page.

The point of the sample is the typed payloads. `EPC`, `Event` and `VCard` objects are passed to
`QrCodeSignOptions.Data`, and GroupDocs.Signature encodes each one in the format that banking
apps, calendars and phone address books already understand. The run finishes by reading two of
the codes back, which is how an accounts team would check an invoice before it goes out.

Everything here was run with GroupDocs.Signature 26.12.0 on .NET 10. All names, numbers and
addresses in the inputs are fictional.

## Use Case Scenarios

Billing systems that want an invoice a customer can pay by pointing a phone at it. Ticketing
for events and transport, where the entrance code and the stub code have to be different.
Letters and proposals carrying a contact card nobody has to type in. Certificates, diplomas and
compliance documents where each page should be verifiable on its own, because pages get copied
and separated.

## The Problem

Putting a QR code on a PDF is usually done in two steps: generate a PNG with one library, then
place it on the page with another. Each step brings its own problems. Generating the payload
means writing out a format by hand - the EPC payment specification, an iCalendar block, a
vCard - where a misplaced line break produces a code that scans into nothing useful. Placing
the image means working out coordinates in whatever unit the PDF library uses, and redoing the
work when the page size changes.

Reading the codes back is the part that usually gets skipped. Without it, a wrong IBAN or a
truncated link travels out with thousands of documents and nobody notices until a customer
complains.

### Common Challenges

The hard parts are not drawing the squares. They are the payload format, placement that
survives a different page size, keeping a code legible after styling it in brand colours, and
getting the data back out of a finished document in a form you can compare against your
records.

## The Solution

GroupDocs.Signature treats a QR code as a signature on a document, so one `Sign` call takes the
source file, one or more option objects, and writes the result. Three things in this API remove
most of the work above.

Typed payloads: assign an `EPC`, `Event` or `VCard` instance to `Data` and the encoding is the
library's problem, not yours. Search gives the same objects back through `GetData<T>()`.

Two placement models: absolute `Left`/`Top` when the document has a box the code must sit in,
or `HorizontalAlignment` with `VerticalAlignment` and a `Margin` when it should stay in a corner
on any page size. `AllPages` repeats one option across every page.

Appearance without a second tool: `ForeColor`, `Background`, `Border`, `InnerMargins` for the
quiet zone, `Transparency`, `RotationAngle` and `LogoStream` for a logo in the middle of the
code.

## Implementation Workflow

1. Open the document with `new Signature(path)`.
2. Build one `QrCodeSignOptions` per code: payload, position, size, appearance.
3. Pass a single option or a `List<SignOptions>` to `Sign`, and read `Succeeded.Count`.
4. Verify by searching the output with `QrCodeSearchOptions` and decoding with `GetData<T>()`.

## Requirements

- **.NET** - 10.0 SDK; the sample is a console project
- **Package** - GroupDocs.Signature 26.12.0 from NuGet
- **Fonts** - the default system fonts; nothing special is needed for QR codes
- **Licence** - optional; without one, evaluation mode accepts documents of up to 2 pages, which
  is enough for every input here

## Project Structure

```
real-life-qr-codes-on-pdf-dotnet/
|
├── Program.cs                      all six methods, one per scenario plus two readers
├── QrCodesOnPdf.csproj             net10.0, GroupDocs.Signature 26.12.0
└── documents/
    ├── invoice.pdf                 payment box left empty for the code
    ├── event-ticket.pdf            one page, stub on the right
    ├── business-letter.pdf         letterhead with a free top-right corner
    ├── certificate.pdf             two pages
    └── logo.png                    placed in the middle of the contact code
```

Running the project writes four files into `Result/`, which is not committed. Each one is the
input document with its codes added; nothing else about the file changes.

## Practical Examples

### Use Case: a payment code on an invoice

```csharp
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
    Left = 420, Top = 672, Width = 100, Height = 100
};

return signature.Sign(outputPath, options).Succeeded.Count;
```

`EPC` is the European Payments Council payload, the one behind a GiroCode. The beneficiary,
IBAN, BIC, amount and remittance reference go in as properties and come out as a code a banking
app fills a transfer form from. Absolute `Left`/`Top` are right for this document, because the
invoice already has an empty area inside its payment box and the code belongs exactly there.

### Use Case: three codes on an event ticket

```csharp
var entrance = new QrCodeSignOptions("TICKET:HLDC26-A7K3-0198;PASS:FULL-2D;SEAT:F21",
    QrCodeTypes.QR)
{
    Left = 292, Top = 140, Width = 108, Height = 108,
    ForeColor = BrandBlue,
    Background = new Background { Color = BrandLight },
    Border = new Border
    {
        Visible = true, Color = BrandBlue, Weight = 1.5, DashStyle = DashStyle.Solid
    },
    InnerMargins = new Padding(6)
};

var stub = new QrCodeSignOptions("HLDC26-A7K3-0198-STUB", QrCodeTypes.Aztec)
{
    Left = 450, Top = 200, Width = 82, Height = 82,
    RotationAngle = 90,
    Background = new Background { Color = Color.White },
    InnerMargins = new Padding(4)
};

var options = new List<SignOptions> { entrance, calendar, stub };
return signature.Sign(outputPath, options).Succeeded.Count;
```

Three codes, one `Sign` call. The entrance code is styled: brand foreground, a light background,
a solid border and an inner margin, which is the quiet zone a scanner needs to find the pattern.
The calendar code, left out of the snippet above, carries an `Event` object with title, location
and start and end dates, so a phone offers to save it. The stub is an Aztec code turned 90
degrees, because the stub on this ticket is a narrow vertical strip.

Keep `InnerMargins` when you add a background or a border. Without a quiet zone a bordered code
reads badly, and that failure only shows up on a real phone, never in the PDF.

### Use Case: a contact card with a logo on a letter

```csharp
var card = new VCard
{
    FirstName = "Mira", LastName = "Kovalen",
    Company = "Bluefield Office Supplies GmbH",
    JobTitle = "Partnerships Manager",
    WorkPhone = "+1 555 0142",
    Email = "mira.kovalen@example.com",
    Url = "https://www.example.com",
    WorkAddress = new Address
    {
        Street = "Harbor Lane 17", City = "Lakemoor", ZIP = "48213", Country = "Freeland"
    }
};

var options = new QrCodeSignOptions
{
    EncodeType = QrCodeTypes.QR,
    Data = card,
    LogoStream = logo,
    Width = 96, Height = 96,
    HorizontalAlignment = HorizontalAlignment.Right,
    VerticalAlignment = VerticalAlignment.Top,
    Margin = new Padding { Right = 40, Top = 96 }
};
```

Scanning this code saves the sender as a phone contact. `LogoStream` puts the company mark in
the middle of the pattern, which QR codes tolerate because of their error correction, and
alignment with a margin keeps the code in the top right corner whatever the page size is. Open
the logo stream with `using` and let it live until `Sign` returns.

### Use Case: a verification code on every page

```csharp
var options = new QrCodeSignOptions(CertificateUrl, QrCodeTypes.QR)
{
    AllPages = true,
    Width = 80, Height = 80,
    HorizontalAlignment = HorizontalAlignment.Left,
    VerticalAlignment = VerticalAlignment.Bottom,
    Margin = new Padding { Left = 58, Bottom = 92 },
    ForeColor = BrandBlue,
    Transparency = 0.1
};
```

`AllPages` applies one option to each page, so a single page torn out of the certificate still
links back to the issuer. `Transparency` of 0.1 lets the code sit on a decorated background
without fighting it; push it much higher and scanners start to struggle.

### Use Case: reading the codes back

```csharp
var found = signature.Search<QrCodeSignature>(new QrCodeSearchOptions { AllPages = true });
foreach (QrCodeSignature qr in found)
{
    EPC? payment = qr.GetData<EPC>();
    if (payment == null) continue;

    Console.WriteLine($"Payment QR on page {qr.PageNumber}: {payment.Name}, " +
                      $"IBAN {payment.IBAN}, {payment.Amount:0.00} EUR");
    return payment.IBAN == ExpectedIban && Math.Abs(payment.Amount - 1284.50) < 0.001;
}
```

`GetData<EPC>()` turns the code's text back into the object it was built from, so the check is a
comparison of fields rather than string matching. The second reader narrows the search with
`Text` plus `MatchType.Contains` and counts the verification codes, expecting one per page.

## Which part would I get right first?

The payload type. Styling and placement are visible the moment you open the output, so mistakes
there are self-correcting. A wrong payload is not: the code renders, scans, and silently carries
the wrong IBAN or a link to nowhere. Build it from `EPC`, `Event` or `VCard`, then read it back
in the same run and compare the fields.

## Benefits

One library covers the whole job, so there is no PNG hand-off between a code generator and a PDF
writer, and no temporary image files to clean up. The typed payloads mean the formats that are
easy to get wrong are the library's responsibility, and `GetData<T>()` makes verification a
field comparison instead of a regular expression.

Placement has two modes for two real situations, which is what stops the usual rewrite when a
document changes size. Appearance options cover the branding requests designers actually make,
with the quiet zone exposed as `InnerMargins` so a styled code stays scannable.

I added the read-back step to this sample after watching how the verification question comes up
in support threads: the signing side is easy to believe, and the only way to know a batch is
correct is to decode one of the finished documents.

## Related Use Cases and Resources

For more about QR codes with GroupDocs.Signature for .NET, these pages go further:

* **Four Real Documents, Four QR Code Jobs in C#** - the same build explained end to end, with
  the payload formats and the placement decisions:
  [Read the article](https://blog.groupdocs.com/signature/qr-codes-on-pdf-invoices-tickets-payments-net/)

* **QR Codes on Invoices, Tickets and Certificates: Method Guide** - six methods with the
  considerations for each:
  [Read the article](https://docs.groupdocs.com/signature/net/use-cases/qr-codes-on-pdf-invoices-tickets-payments/)

* **eSign a Document with a QR Code Signature in .NET** - the full `QrCodeSignOptions` surface:
  [Read the article](https://docs.groupdocs.com/signature/net/esign-document-with-qr-code-signature/)

* **Search for QR Code e-Signatures** - finding codes in a finished document:
  [Read the article](https://docs.groupdocs.com/signature/net/search-for-qr-code-e-signatures/)

* **Advanced Search for QR Code Signatures** - text matching, page selection and the data
  objects:
  [Read the article](https://docs.groupdocs.com/signature/net/advanced-search-for-qr-code-signatures/)

* **Delete QR Code Signatures from Documents** - removing a code you added:
  [Read the article](https://docs.groupdocs.com/signature/net/delete-qr-code-signatures-from-documents/)

## Keywords

`qr code pdf`, `qr code c#`, `groupdocs signature`, `epc qr code`, `girocode`, `sepa payment
qr`, `vcard qr code`, `event qr code`, `aztec code`, `qr code with logo`, `qr code all pages`,
`qr code search`, `getdata`, `invoice payment code`, `event ticket qr`, `certificate
verification qr`, `qr code styling`, `quiet zone`, `rotation angle`, `dotnet pdf signing`

## Support

For technical support, visit:
- [Free Support Forum](https://forum.groupdocs.com/c/signature/13)
- [Product Documentation](https://docs.groupdocs.com/signature/net/)
- [API Reference](https://reference.groupdocs.com/signature/net/)
- [Get Temporary License](https://purchase.groupdocs.com/temp-license/100124)

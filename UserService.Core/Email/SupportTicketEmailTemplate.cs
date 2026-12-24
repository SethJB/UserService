using UserService.Core.DTOs;

namespace UserService.Core.Email;

public static class SupportTicketEmailTemplate
{
    public static string BuildSubject(string ticketSubject) =>
        $"ATTENTION: {ticketSubject}";

    public static string BuildBody(SupportTicketResponseDto ticket) => $"""
        <!DOCTYPE html>
        <html lang="en">
        <head>
            <meta charset="UTF-8">
            <meta name="viewport" content="width=device-width, initial-scale=1.0">
        </head>
        <body style="margin:0;padding:0;background-color:#f4f4f4;font-family:Arial,sans-serif;">
          <table width="100%" cellpadding="0" cellspacing="0" style="background-color:#f4f4f4;padding:32px 0;">
            <tr>
              <td align="center">
                <table width="600" cellpadding="0" cellspacing="0" style="background-color:#ffffff;border-radius:8px;overflow:hidden;box-shadow:0 2px 8px rgba(0,0,0,0.08);">

                  <!-- Header -->
                  <tr>
                    <td style="background-color:#c0392b;padding:28px 36px;">
                      <h1 style="margin:0;color:#ffffff;font-size:20px;font-weight:700;">
                        &#9888;&#65039; New Support Ticket Submitted
                      </h1>
                      <p style="margin:6px 0 0;color:#f5c6c6;font-size:13px;">
                        Ticket #{ticket.TicketNumber} &mdash; {ticket.CreatedAt:dddd, MMMM d, yyyy h:mm tt} UTC
                      </p>
                    </td>
                  </tr>

                  <!-- Details -->
                  <tr>
                    <td style="padding:32px 36px 0;">
                      <table width="100%" cellpadding="0" cellspacing="0">
                        <tr>
                          <td style="padding:10px 0;border-bottom:1px solid #f0f0f0;">
                            <span style="display:block;font-size:11px;text-transform:uppercase;letter-spacing:0.5px;color:#999;margin-bottom:4px;">Subject</span>
                            <span style="font-size:15px;font-weight:600;color:#222;">{ticket.Subject}</span>
                          </td>
                        </tr>
                        <tr>
                          <td style="padding:10px 0;border-bottom:1px solid #f0f0f0;">
                            <span style="display:block;font-size:11px;text-transform:uppercase;letter-spacing:0.5px;color:#999;margin-bottom:4px;">Submitted By</span>
                            <span style="font-size:15px;color:#222;">{ticket.UserFirstName} {ticket.UserLastName}</span>
                          </td>
                        </tr>
                        <tr>
                          <td style="padding:10px 0;border-bottom:1px solid #f0f0f0;">
                            <span style="display:block;font-size:11px;text-transform:uppercase;letter-spacing:0.5px;color:#999;margin-bottom:4px;">Email Address</span>
                            <span style="font-size:15px;color:#2980b9;">{(ticket.UserEmail.Length > 0 ? ticket.UserEmail : ticket.UserPhone)}</span>
                          </td>
                        </tr>
                      </table>
                    </td>
                  </tr>

                  <!-- Description -->
                  <tr>
                    <td style="padding:28px 36px 36px;">
                      <p style="margin:0 0 10px;font-size:11px;text-transform:uppercase;letter-spacing:0.5px;color:#999;">Description</p>
                      <div style="background-color:#f9f9f9;border-left:4px solid #c0392b;border-radius:0 4px 4px 0;padding:16px 20px;">
                        <p style="margin:0;font-size:15px;color:#444;line-height:1.7;white-space:pre-wrap;">{ticket.Description}</p>
                      </div>
                    </td>
                  </tr>

                  <!-- Footer -->
                  <tr>
                    <td style="background-color:#f4f4f4;padding:16px 36px;border-top:1px solid #eee;text-align:center;">
                      <p style="margin:0;font-size:12px;color:#aaa;">
                        This is an automated notification from the User Service. Please do not reply to this email.
                      </p>
                    </td>
                  </tr>

                </table>
              </td>
            </tr>
          </table>
        </body>
        </html>
        """;
}

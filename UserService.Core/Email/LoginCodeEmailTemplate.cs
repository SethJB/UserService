namespace UserService.Core.Email;

public static class LoginCodeEmailTemplate
{
    public static string BuildSubject() => "Your login verification code";

    public static string BuildBody(string firstName, string code) => $"""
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
                    <td style="background-color:#2c3e50;padding:28px 36px;">
                      <h1 style="margin:0;color:#ffffff;font-size:20px;font-weight:700;">
                        Verify your login
                      </h1>
                      <p style="margin:6px 0 0;color:#bdc3c7;font-size:13px;">
                        This code expires in 10 minutes
                      </p>
                    </td>
                  </tr>

                  <!-- Body -->
                  <tr>
                    <td style="padding:36px;">
                      <p style="margin:0 0 24px;font-size:15px;color:#444;">
                        Hi {firstName}, use the code below to complete your sign-in.
                      </p>
                      <div style="text-align:center;margin:0 0 24px;">
                        <span style="display:inline-block;background-color:#f4f4f4;border-radius:8px;padding:16px 32px;font-size:36px;font-weight:700;letter-spacing:12px;color:#2c3e50;">
                          {code}
                        </span>
                      </div>
                      <p style="margin:0;font-size:13px;color:#999;">
                        If you did not attempt to sign in, you can safely ignore this email.
                      </p>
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

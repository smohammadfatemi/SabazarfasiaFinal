using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
namespace SabaZarfAsiaBackup;
public static class EmailNotifier {
 public static void Send(EmailSettings cfg,string subject,string body){
  if(string.IsNullOrWhiteSpace(cfg.SmtpHost)||string.IsNullOrWhiteSpace(cfg.FromAddress)||string.IsNullOrWhiteSpace(cfg.ToAddress))throw new InvalidOperationException("تنظیمات SMTP کامل نیست.");
  using var msg=new MailMessage{From=new MailAddress(cfg.FromAddress,cfg.FromName),Subject=subject,Body=body,IsBodyHtml=false};msg.To.Add(cfg.ToAddress);
  using var smtp=new SmtpClient(cfg.SmtpHost,cfg.SmtpPort){EnableSsl=cfg.EnableSsl,DeliveryMethod=SmtpDeliveryMethod.Network,Timeout=15000};
  if(!string.IsNullOrWhiteSpace(cfg.Username))smtp.Credentials=new NetworkCredential(cfg.Username,Decrypt(cfg.ProtectedPassword));
  smtp.Send(msg);
 }
 private static string Decrypt(string encrypted){if(string.IsNullOrWhiteSpace(encrypted))return "";try{return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(encrypted),null,DataProtectionScope.CurrentUser));}catch{return encrypted;}}
}

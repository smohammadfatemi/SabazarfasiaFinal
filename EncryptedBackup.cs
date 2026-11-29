using System.Security.Cryptography;
using System.Text;
namespace SabaZarfAsiaBackup;
public static class EncryptedBackup {
 private static readonly byte[] Magic=Encoding.ASCII.GetBytes("SZAENC1!");
 private const int ChunkSize=4*1024*1024;
 public static string ProtectPassword(string password){if(string.IsNullOrEmpty(password))return "";return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(password),null,DataProtectionScope.CurrentUser));}
 public static string UnprotectPassword(string protectedValue){if(string.IsNullOrEmpty(protectedValue))throw new InvalidOperationException("برای رمزنگاری، رمز بکاپ تعیین نشده است.");return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(protectedValue),null,DataProtectionScope.CurrentUser));}
 public static void EncryptFile(string source,string destination,string password){
  if(string.IsNullOrWhiteSpace(password))throw new InvalidOperationException("رمز بکاپ خالی است.");
  byte[] salt=RandomNumberGenerator.GetBytes(16),noncePrefix=RandomNumberGenerator.GetBytes(8),key=Rfc2898DeriveBytes.Pbkdf2(password,salt,600000,HashAlgorithmName.SHA256,32);
  try{using var input=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.Read);using var output=new FileStream(destination,FileMode.CreateNew,FileAccess.Write,FileShare.None);output.Write(Magic);output.Write(salt);output.Write(noncePrefix);
   using var aes=new AesGcm(key,16);byte[] plain=new byte[ChunkSize],cipher=new byte[ChunkSize],tag=new byte[16];uint counter=0;
   while(true){int n=0;while(n<plain.Length){int r=input.Read(plain,n,plain.Length-n);if(r==0)break;n+=r;}if(n==0)break;
    byte[] nonce=new byte[12];Buffer.BlockCopy(noncePrefix,0,nonce,0,8);BitConverter.GetBytes(counter++).CopyTo(nonce,8);
    aes.Encrypt(nonce,plain.AsSpan(0,n),cipher.AsSpan(0,n),tag);
    output.Write(BitConverter.GetBytes(n));output.Write(cipher,0,n);output.Write(tag);Array.Clear(plain,0,n);Array.Clear(cipher,0,n);
   }
   output.Write(BitConverter.GetBytes(0));output.Flush(true);
  }finally{CryptographicOperations.ZeroMemory(key);}
 }
 public static void DecryptFile(string source,string destination,string password){
  using var input=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.Read);byte[] magic=new byte[8];ReadExactly(input,magic);if(!magic.SequenceEqual(Magic))throw new InvalidDataException("فرمت فایل رمزنگاری‌شده معتبر نیست.");
  byte[] salt=new byte[16],prefix=new byte[8];ReadExactly(input,salt);ReadExactly(input,prefix);byte[] key=Rfc2898DeriveBytes.Pbkdf2(password,salt,600000,HashAlgorithmName.SHA256,32);
  try{using var output=new FileStream(destination,FileMode.Create,FileAccess.Write,FileShare.None);using var aes=new AesGcm(key,16);uint counter=0;
   while(true){byte[] lenBytes=new byte[4];ReadExactly(input,lenBytes);int n=BitConverter.ToInt32(lenBytes);if(n==0)break;if(n<0||n>ChunkSize)throw new InvalidDataException("اندازه بلوک رمز غیرمجاز است.");
    byte[] cipher=new byte[n],tag=new byte[16],plain=new byte[n],nonce=new byte[12];ReadExactly(input,cipher);ReadExactly(input,tag);Buffer.BlockCopy(prefix,0,nonce,0,8);BitConverter.GetBytes(counter++).CopyTo(nonce,8);
    aes.Decrypt(nonce,cipher,tag,plain);output.Write(plain);CryptographicOperations.ZeroMemory(plain);
   }output.Flush(true);
  }finally{CryptographicOperations.ZeroMemory(key);}
 }
 private static void ReadExactly(Stream s,byte[] b){int off=0;while(off<b.Length){int n=s.Read(b,off,b.Length-off);if(n==0)throw new EndOfStreamException("فایل رمزنگاری‌شده ناقص است.");off+=n;}}
}
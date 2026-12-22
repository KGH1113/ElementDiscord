using System;
using System.Security.Cryptography;
using System.Text;

namespace ElementDiscord.Discord.Auth;

// Proof that whoever redeems a sign-in's code is who asked for it (RFC 7636), in place of a client secret.
internal static class Pkce
{
  // 43 characters: 32 random bytes.
  public static string Secret()
  {
    var bytes = new byte[32];
    using var random = RandomNumberGenerator.Create();
    random.GetBytes(bytes);
    return Encode(bytes);
  }

  public static string Challenge(string verifier)
  {
    using var hash = SHA256.Create();
    return Encode(hash.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
  }

  private static string Encode(byte[] bytes) =>
    Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

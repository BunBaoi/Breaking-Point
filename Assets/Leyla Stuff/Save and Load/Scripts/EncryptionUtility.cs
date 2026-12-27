using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

public static class EncryptionUtility
{
	private static readonly string EncryptionKey = "Makka pakka akka wakka mikka makka moo!";

	private static byte[] GetKey()
	{
		using SHA256 sHA = SHA256.Create();
		return sHA.ComputeHash(Encoding.UTF8.GetBytes(EncryptionKey));
	}

	public static string Encrypt(string plainText)
	{
		byte[] key = GetKey();
		using Aes aes = Aes.Create();
		aes.Key = key;
		aes.GenerateIV();
		byte[] iV = aes.IV;
		ICryptoTransform transform = aes.CreateEncryptor(aes.Key, aes.IV);
		using MemoryStream memoryStream = new MemoryStream();
		memoryStream.Write(iV, 0, iV.Length);
		using (CryptoStream stream = new CryptoStream(memoryStream, transform, CryptoStreamMode.Write))
		{
			using StreamWriter streamWriter = new StreamWriter(stream);
			streamWriter.Write(plainText);
		}
		return Convert.ToBase64String(memoryStream.ToArray());
	}

	public static string Decrypt(string cipherText)
	{
		byte[] key = GetKey();
		byte[] array = Convert.FromBase64String(cipherText);
		using Aes aes = Aes.Create();
		aes.Key = key;
		byte[] array2 = new byte[16];
		Array.Copy(array, 0, array2, 0, array2.Length);
		aes.IV = array2;
		int num = array2.Length;
		int num2 = array.Length - num;
		byte[] array3 = new byte[num2];
		Array.Copy(array, num, array3, 0, num2);
		ICryptoTransform transform = aes.CreateDecryptor(aes.Key, aes.IV);
		using MemoryStream stream = new MemoryStream(array3);
		using CryptoStream stream2 = new CryptoStream(stream, transform, CryptoStreamMode.Read);
		using StreamReader streamReader = new StreamReader(stream2);
		return streamReader.ReadToEnd();
	}
}

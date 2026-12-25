Imports System
Imports System.Security.Cryptography

''' <summary>
''' Hachage sécurisé PBKDF2-SHA256 des mots de passe (VB.NET).
''' </summary>
Public NotInheritable Class PasswordSecurityHelper
    Private Const SaltSize As Integer = 16
    Private Const HashSize As Integer = 32
    Private Const Iterations As Integer = 100000

    Private Sub New()
    End Sub

    Public Shared Function HashPassword(plainPassword As String) As String
        If String.IsNullOrEmpty(plainPassword) Then
            Throw New ArgumentException("Le mot de passe ne peut pas être vide.", NameOf(plainPassword))
        End If

        Dim salt(SaltSize - 1) As Byte
        RandomNumberGenerator.Fill(salt)

        Dim hash As Byte() = Rfc2898DeriveBytes.Pbkdf2(
            plainPassword,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            HashSize)

        Return String.Format("{0}.{1}.{2}",
                             Iterations,
                             Convert.ToBase64String(salt),
                             Convert.ToBase64String(hash))
    End Function

    Public Shared Function VerifyPassword(plainPassword As String, storedHash As String) As Boolean
        If String.IsNullOrEmpty(plainPassword) OrElse String.IsNullOrWhiteSpace(storedHash) Then
            Return False
        End If

        Dim segments As String() = storedHash.Split("."c)
        If segments.Length <> 3 Then
            Return False
        End If

        Dim iter As Integer = 0
        If Not Integer.TryParse(segments(0), iter) OrElse iter <= 0 Then
            Return False
        End If

        Try
            Dim salt As Byte() = Convert.FromBase64String(segments(1))
            Dim expectedHash As Byte() = Convert.FromBase64String(segments(2))

            Dim actualHash As Byte() = Rfc2898DeriveBytes.Pbkdf2(
                plainPassword,
                salt,
                iter,
                HashAlgorithmName.SHA256,
                expectedHash.Length)

            Return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash)
        Catch
            Return False
        End Try
    End Function

    Public Shared Function ComputeTokenHash(rawToken As String) As String
        If String.IsNullOrEmpty(rawToken) Then
            Return String.Empty
        End If

        Dim bytes As Byte() = System.Text.Encoding.UTF8.GetBytes(rawToken)
        Dim digest As Byte() = SHA256.HashData(bytes)
        Return Convert.ToHexString(digest)
    End Function
End Class

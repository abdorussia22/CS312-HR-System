using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;

namespace HRSystem.Network
{
    // TCP بيبعت بايتات متصلة من غير حدود بين الرسايل،
    // فبنحط في أول كل رسالة 4 بايت فيهم طولها (Message Framing)
    public static class NetProtocol
    {
        public const int MaxMessageSize = 64 * 1024;

        public static async Task WriteMessageAsync(NetworkStream stream, string message, CancellationToken token)
        {
            byte[] payload = Encoding.UTF8.GetBytes(message);
            if (payload.Length > MaxMessageSize)
                throw new InvalidDataException("Message is too large.");

            byte[] frame = new byte[4 + payload.Length];
            BinaryPrimitives.WriteInt32BigEndian(frame, payload.Length);
            payload.CopyTo(frame, 4);

            await stream.WriteAsync(frame, token);
            await stream.FlushAsync(token);
        }

        // بيرجّع null لو الطرف التاني قفل الاتصال
        public static async Task<string?> ReadMessageAsync(NetworkStream stream, CancellationToken token)
        {
            byte[] header = new byte[4];
            if (!await ReadExactAsync(stream, header, token)) return null;

            int length = BinaryPrimitives.ReadInt32BigEndian(header);
            if (length < 0 || length > MaxMessageSize)
                throw new InvalidDataException("Invalid message length: " + length);

            byte[] payload = new byte[length];
            if (!await ReadExactAsync(stream, payload, token)) return null;

            return Encoding.UTF8.GetString(payload);
        }

        // ReadAsync ممكن يرجّع أقل من المطلوب، فبنكرر لحد ما نكمّل
        private static async Task<bool> ReadExactAsync(NetworkStream stream, byte[] buffer, CancellationToken token)
        {
            int offset = 0;
            while (offset < buffer.Length)
            {
                int read = await stream.ReadAsync(buffer.AsMemory(offset, buffer.Length - offset), token);
                if (read == 0) return false;
                offset += read;
            }
            return true;
        }
    }
}
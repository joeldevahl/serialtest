using System.Diagnostics;
using System.IO.Ports;
using System.Reflection;

byte GetChecksum(byte[] buff, int len)
{
    byte sum = 0;
    for(int i = 0; i < len; i++)
    {
        sum = (byte)(sum + buff[i]);
    }
    sum = (byte)((~sum) + 1);
    return sum;
}

void AddCheckSum(byte[] buff, int len)
{
    buff[len] = GetChecksum(buff, len);
}

var serial = new SerialPort("COM9", 115200);
serial.Open();

int byteCount = 0;
byte[] commandBuffer = new byte[256];

void GetVersionCommand(byte[] buff)
{
    byteCount = 5;
    buff[0] = 0xA0;
    buff[1] = 0x03;
    buff[2] = 0xFF;
    buff[3] = 0x72;
    AddCheckSum(buff, 4);
}

void WriteVersionResponse(byte[] buff)
{
    Debug.Assert(buff[0] == 0xA0);
    Debug.Assert(buff[1] == 0x05);
    Debug.Assert(buff[3] == 0x72);
    Debug.Assert(buff[6] == GetChecksum(buff, 6));

    var major = buff[4];
    var minor = buff[5];
    Console.Write("Version: {0}.{1}\n", major, minor);
}

GetVersionCommand(commandBuffer);
serial.Write(commandBuffer, 0, byteCount);

var readState = 0;
var numCommandBytes = 0;
while (true)
{
    if (readState == 0 && serial.BytesToRead > 0)
    {
        var b = (byte)serial.ReadByte();
        if (b == 0xA0)
        {
            readState = 1;
        }
        else
        {
            Console.WriteLine("Unexpected byte: 0x{0:X}", b);
        }
    }
    else if (readState == 1 && serial.BytesToRead > 0)
    {
        numCommandBytes = (byte)serial.ReadByte();
        readState = 2;
    }
    else if (readState == 2 && serial.BytesToRead >= numCommandBytes)
    {
        byte[] bytes = new byte[numCommandBytes + 2];
        bytes[0] = 0xA0;
        bytes[1] = (byte)numCommandBytes;
        serial.Read(bytes, 2, numCommandBytes);

        if (bytes[3] == 0x72)
        {
            WriteVersionResponse(bytes);
        }
        else
        {
            Console.Write("Unknown command response: ");
            foreach (var b in bytes)
            {
                Console.Write("0x{0:X} ", b);
            }
            Console.WriteLine();
        }
        
        readState = 0;
    }
}

Console.WriteLine("Hello, World!");

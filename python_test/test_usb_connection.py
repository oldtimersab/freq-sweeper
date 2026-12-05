"""Connect to the RTB2 oscilloscope over USB and query its identity.

Usage:
    python test_usb_connection.py [resource_name]

If resource_name is omitted, the script lists the USB instruments it can
see and uses the only one if there is exactly one. With pyvisa-py (the
backend on macOS) USB resource names look like
USB0::<vendor id>::<model code>::<serial number>::INSTR — the model name
is not part of the string, so pass the exact name as an argument if more
than one USB instrument is connected.

Requires: pyvisa, pyvisa-py and pyusb (see requirements.txt).
"""

import sys

import pyvisa


def main() -> None:
    rm = pyvisa.ResourceManager()

    if len(sys.argv) > 1:
        resource_name = sys.argv[1]
    else:
        usb_resources = [r for r in rm.list_resources() if r.startswith("USB")]
        if not usb_resources:
            print("No USB instruments found.")
            print("Check that the scope is connected and powered on.")
            sys.exit(1)
        if len(usb_resources) > 1:
            print(f"Found {len(usb_resources)} USB instruments:")
            for r in usb_resources:
                print(f"  {r}")
            print("Pass the RTB2's resource name as an argument.")
            sys.exit(1)
        resource_name = usb_resources[0]

    try:
        scope = rm.open_resource(resource_name)
    except (pyvisa.VisaIOError, ValueError) as exc:
        print(f"Could not open {resource_name}: {exc}")
        print("Check that the scope is connected and powered on.")
        sys.exit(1)

    try:
        scope.timeout = 5000  # ms, so we don't hang forever if no reply comes
        response = scope.query("*IDN?").strip()
        print(response)
        if "rtb2" not in response.lower():
            print(
                f"Warning: the *IDN? response does not mention 'RTB2' — "
                f"is {resource_name} really the oscilloscope?"
            )
    finally:
        scope.close()


if __name__ == "__main__":
    main()

# TDP Local Bridge สำหรับ Windows 11

บริการในเครื่องสำหรับเชื่อมเว็บไซต์ HTTPS กับ Windows Smart Card API (winscard.dll) โดยตรง

## ดาวน์โหลดแบบไฟล์ .exe
1. เปิดแท็บ **Actions** ของ Repository `shph-watko/tdp`
2. เลือก workflow **Build TDP Local Bridge**
3. เปิดผลการทำงานล่าสุดที่สำเร็จ
4. ดาวน์โหลด Artifact ชื่อ `tdp-local-bridge-win-x64` และแตก ZIP
5. เปิด `TdpBridge.exe` (ครั้งแรก Windows SmartScreen อาจแสดงคำเตือนสำหรับไฟล์ที่ยังไม่มีการลงนาม ให้ตรวจสอบแหล่งที่มาก่อนอนุญาต)

ถ้าต้องการ build เอง ให้ติดตั้ง .NET 8 SDK แล้วรัน:
```powershell
Set-ExecutionPolicy -Scope Process Bypass
./run.ps1
```

## เริ่มใช้
1. เสียบ Zoweetek ZW-12027-1 เข้ากับ USB Type-C
2. เปิด `TdpBridge.exe` ค้างไว้ โปรแกรมจะสร้างไฟล์รหัสจับคู่ที่ `%LOCALAPPDATA%\TDP\bridge.key` และแสดงรหัสในหน้าต่าง
3. เปิด https://tdpkokchahai.mywebapp.website/
4. วางรหัสจับคู่ในช่อง Local Bridge แล้วกด **บันทึกรหัสในเครื่องนี้**
5. หาก Chrome/Edge แสดงหน้าต่างสิทธิ์ **Loopback network / Apps on device / Local network access** ให้เลือก **Allow** เพราะหน้าเว็บต้องติดต่อ Local Bridge บนเครื่องนี้
6. กด **ตรวจสอบการเชื่อมต่อ** เลือกเครื่องอ่าน แล้วใส่บัตรก่อนกดอ่าน

## ความปลอดภัย
- Listener bind เฉพาะ `127.0.0.1:17842` ไม่รับการเชื่อมต่อจากเครื่องอื่น
- CORS อนุญาตเฉพาะ origin ของเว็บไซต์ TDP
- ทุก API ต้องมี machine pairing key; เปรียบเทียบแบบ constant-time
- ไม่มีการเขียน card data หรือรูปถ่ายลงไฟล์, log, D1 หรือ R2
- ห้ามเปิดพอร์ต Bridge ออกอินเทอร์เน็ตหรือเปลี่ยน listener ให้รับจากทุก IP

## ข้อมูลที่อ่าน
เลขประจำตัวประชาชน ชื่อไทย/อังกฤษ วันเกิด เพศ ผู้ออกบัตร วันที่ออกและหมดอายุ ที่อยู่ รูปถ่ายจากชิป และ Request ID (ถ้าชิปตอบกลับ)

## หมายเหตุการทดสอบ
โปรแกรมต้องทดสอบกับ Windows 11, Windows Smart Card service, เครื่องอ่านและบัตรทดสอบที่ได้รับอนุญาตก่อนใช้กับข้อมูลจริง การอ่านข้อมูลขึ้นกับสถานะชิปและความเข้ากันได้ของอุปกรณ์

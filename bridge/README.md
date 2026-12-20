# TDP Local Bridge (Windows 11)

บริการในเครื่องสำหรับเชื่อมเว็บไซต์ HTTPS กับ Windows Smart Card/PCSC โดยใช้ Windows Smart Card API (winscard.dll) โดยตรง ไม่ต้องใช้ driver/library จากภายนอกเพิ่มเติมสำหรับชั้น API นี้

## ต้องมี
- Windows 11 (64-bit)
- .NET 8 SDK หรือ Runtime
- เครื่องอ่าน Zoweetek ZW-12027-1 ต่อ USB Type-C
- Windows Smart Card service (SCardSvr) ทำงานอยู่

## เปิดใช้งาน
1. เปิด PowerShell ในโฟลเดอร์นี้
2. รัน `Set-ExecutionPolicy -Scope Process Bypass`
3. รัน `./run.ps1` หรือ `dotnet run --project ./TdpBridge.csproj`
4. คัดลอกรหัสเชื่อมต่อที่แสดงในหน้าต่างไปวางในหน้า TDP แล้วกด “บันทึกรหัสในเครื่องนี้”
5. กด “ตรวจสอบการเชื่อมต่อ” และเลือกเครื่องอ่านที่พบ

ไฟล์รหัสจับคู่ถูกเก็บไว้ใน `%LOCALAPPDATA%\TDP\bridge.key` และโปรแกรมรับคำขอเฉพาะจาก `https://tdpkokchahai.mywebapp.website` เท่านั้น บริการ bind ที่ 127.0.0.1 จึงไม่เปิดรับจากเครื่องอื่นในเครือข่าย

## ข้อมูลบัตร
อ่านข้อมูลโดย APDU ของ Thai Personal DF: เลขประจำตัว, ชื่อไทย/อังกฤษ, วันเกิด, เพศ, ผู้ออกบัตร, วันที่ออก/หมดอายุ, ที่อยู่, request ID และภาพถ่าย 20 ส่วน ข้อมูลตอบกลับถูกส่งตรงไปยังแท็บเบราว์เซอร์ในเครื่องเท่านั้น ไม่มีการเขียนข้อมูลบัตรลงไฟล์หรือ log

## หมายเหตุ
โปรแกรมยังต้องทดสอบกับเครื่องอ่านและบัตรจริงบน Windows 11 ก่อนใช้ปฏิบัติงาน การอ่านสำเร็จขึ้นอยู่กับ driver/firmware, Windows Smart Card service, สถานะชิป และรูปแบบชิปบัตรจริง หากอ่านไม่สำเร็จให้ถอด/เสียบบัตรใหม่และตรวจสอบ Device Manager ก่อน

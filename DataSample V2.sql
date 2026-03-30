-- =========================================================
--  STOMS - Sample Data Insert Script (v6)
--  Ngày hiện tại: 29/03/2026
--  Phạm vi thời gian: ±2 tuần (15/03/2026 ~ 12/04/2026)
--
--  REQUEST CASES:
--  REQ-001 (id=1): COMPLETED   — 3 sessions COMPLETED, task_report, expense
--  REQ-002 (id=2): CANCELLED   — Manager cancel sau Published, sessions Assigned→Cancelled
--  REQ-003 (id=3): PUBLISHED   — 3 sessions ASSIGNED, session 3 có 2 team
--  REQ-004 (id=4): ASSIGNING   — session 1 Assigning, session 2 AssignmentRejected
--  REQ-005 (id=5): APPROVED    — sessions Approved, TL chưa phân công
--  REQ-006 (id=6): ASSIGNING   — 1 session ONGOING (đang diễn ra hôm nay 01/04)
--  REQ-007 (id=7): PENDING     — Bị Reject Lần 1+2 → PC sửa → Pending lại
--  REQ-008 (id=8): PENDING     — Vừa tạo, chưa duyệt
--  REQ-009 (id=9): COMPLETED   — Mix: 2 sessions COMPLETED + 1 session CANCELLED
--
--  BORROWING CASES:
--  BOR-001: RETURNED (Tello#3 đã trả)
--  BOR-002: BORROWED (Dobot#3 đang mượn, chưa đến hạn)
--  BOR-003: OVERDUE  (RPi#2 quá hạn + báo LOST)
--  BOR-004: RETURNED nhưng 1 item DAMAGED (uArm#2 bị hỏng)
-- =========================================================

-- =========================
-- TRUNCATE ALL (reset sạch trước khi insert)
-- =========================
TRUNCATE TABLE
  audit_logs, notifications,
  contributions, expenses, transactions, wallets,
  task_reports, contracts, attachments,
  attendance, assignments, team_sessions, sessions, requests,
  equipment_borrowings, equipment_reservations, borrowings, reservations, equipment, categories,
  event_session_skills, event_session_topics, event_sessions,
  subject_sessions, events,
  subject_skills, course_subjects, subjects, courses,
  member_skills, team_topics, members, teams, skills, topics,
  auth_sessions, user_devices, users, roles
RESTART IDENTITY CASCADE;

-- =========================
-- A) ROLES
-- =========================
INSERT INTO roles (role_name) VALUES
  ('manager'),             -- role_id=1
  ('team leader'),         -- role_id=2
  ('program coordinator'), -- role_id=3
  ('teacher'),             -- role_id=4
  ('ta'),                  -- role_id=5
  ('equipment manager');   -- role_id=6

-- =========================
-- B) USERS
-- user_id=1  : manager
-- user_id=2  : equipment manager 1 (Tran Quoc Bao)
-- user_id=3  : equipment manager 2 (Nguyen Lan Anh)
-- user_id=4  : PC1 (Nguyen Thi Hoa)
-- user_id=5  : PC2 (Tran Minh Duc)
-- user_id=6  : TL Drone (Le Anh Khoa)
-- user_id=7  : TL ArmBot (Pham Thi Ngoc)
-- user_id=8..11  : Teacher Drone 1-4
-- user_id=12..15 : Teacher ArmBot 1-4
-- user_id=16..20 : TA Drone 1-5
-- user_id=21..25 : TA ArmBot 1-5
-- =========================
INSERT INTO users (email, password_hash, is_active, role_id) VALUES
  ('manager@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 1),
  ('equipmgr1@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 6),
  ('equipmgr2@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 6),
  ('pc1@fpt.edu.vn',            '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 3),
  ('pc2@fpt.edu.vn',            '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 3),
  ('tl.drone@fpt.edu.vn',       '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 2),
  ('tl.armbot@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 2),
  ('teacher.drone1@fpt.edu.vn', '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),
  ('teacher.drone2@fpt.edu.vn', '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),
  ('teacher.drone3@fpt.edu.vn', '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),
  ('teacher.drone4@fpt.edu.vn', '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),
  ('teacher.arm1@fpt.edu.vn',   '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),
  ('teacher.arm2@fpt.edu.vn',   '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),
  ('teacher.arm3@fpt.edu.vn',   '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),
  ('teacher.arm4@fpt.edu.vn',   '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),
  ('ta.drone1@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('ta.drone2@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('ta.drone3@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('ta.drone4@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('ta.drone5@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('ta.arm1@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('ta.arm2@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('ta.arm3@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('ta.arm4@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('ta.arm5@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5);

-- =========================
-- C) TEAMS
-- =========================
INSERT INTO teams (team_name) VALUES
  ('Team Drone & UAV'),   -- team_id=1
  ('Team Arm Bot');       -- team_id=2

-- =========================
-- D) MEMBERS
-- member_id=1  : Manager          (user=1,  team=NULL)
-- member_id=2  : EquipMgr1        (user=2,  team=NULL)
-- member_id=3  : EquipMgr2        (user=3,  team=NULL)
-- member_id=4  : PC1              (user=4,  team=NULL)
-- member_id=5  : PC2              (user=5,  team=NULL)
-- member_id=6  : TL Drone         (user=6,  team=1)
-- member_id=7  : TL ArmBot        (user=7,  team=2)
-- member_id=8  : Teacher Drone 1 - Vu Hoang Long
-- member_id=9  : Teacher Drone 2 - Dang Thi Mai
-- member_id=10 : Teacher Drone 3 - Bui Van Hung
-- member_id=11 : Teacher Drone 4 - Ngo Thi Lan
-- member_id=12 : Teacher ArmBot 1 - Trinh Van Nam
-- member_id=13 : Teacher ArmBot 2 - Hoang Thi Yen
-- member_id=14 : Teacher ArmBot 3 - Ly Minh Tuan
-- member_id=15 : Teacher ArmBot 4 - Cao Thi Diem
-- member_id=16 : TA Drone 1 - Phan Van An
-- member_id=17 : TA Drone 2 - Dinh Thi Bich
-- member_id=18 : TA Drone 3 - To Minh Cuong
-- member_id=19 : TA Drone 4 - Nguyen Thi Dung
-- member_id=20 : TA Drone 5 - Luu Van Em
-- member_id=21 : TA ArmBot 1 - Mai Thi Phuong
-- member_id=22 : TA ArmBot 2 - Duong Van Quan
-- member_id=23 : TA ArmBot 3 - Huynh Thi Ry
-- member_id=24 : TA ArmBot 4 - Tran Van Son
-- member_id=25 : TA ArmBot 5 - Vo Thi Tam
-- =========================
INSERT INTO members (user_id, team_id, full_name, phone, address, cin, bank_code, bank_name, tax_number) VALUES
  (1,  NULL, 'Nguyen Van Minh',    '0901000001', '1 Le Duan, Q1, TP.HCM',                '079201000001', 'VCB',  'Vietcombank', NULL),
  (2,  NULL, 'Tran Quoc Bao',      '0901000002', '5 Nguyen Hue, Q1, TP.HCM',             '079201000002', 'VCB',  'Vietcombank', NULL),
  (3,  NULL, 'Nguyen Lan Anh',     '0901000003', '10 Dong Khoi, Q1, TP.HCM',             '079201000003', 'TCB',  'Techcombank', NULL),
  (4,  NULL, 'Nguyen Thi Hoa',     '0901111003', '56 Tran Hung Dao, Q1, TP.HCM',         '079201010003', 'VCB',  'Vietcombank', NULL),
  (5,  NULL, 'Tran Minh Duc',      '0901111004', '78 Dinh Tien Hoang, BT, TP.HCM',       '079201010004', 'ACB',  'ACB',         NULL),
  (6,  1,    'Le Anh Khoa',        '0901111001', '12 Nguyen Van Cu, Q5, TP.HCM',         '079201010001', 'VCB',  'Vietcombank', NULL),
  (7,  2,    'Pham Thi Ngoc',      '0901111002', '34 Ly Thuong Kiet, Q10, TP.HCM',       '079201010002', 'TCB',  'Techcombank', NULL),
  (8,  1,    'Vu Hoang Long',      '0901111005', '90 Cach Mang Thang 8, Q3, TP.HCM',     '079201010005', 'MB',   'MB Bank',     '8201110001'),
  (9,  1,    'Dang Thi Mai',       '0901111006', '11 Hoang Dieu, Q4, TP.HCM',            '079201010006', 'BIDV', 'BIDV',        '8201110002'),
  (10, 1,    'Bui Van Hung',       '0901111007', '22 Phan Dang Luu, BT, TP.HCM',         '079201010007', 'VCB',  'Vietcombank', '8201110003'),
  (11, 1,    'Ngo Thi Lan',        '0901111008', '33 Truong Chinh, Tan Binh, TP.HCM',     '079201010008', 'TCB',  'Techcombank', '8201110004'),
  (12, 2,    'Trinh Van Nam',      '0901111009', '44 Le Van Sy, Q3, TP.HCM',             '079201010009', 'ACB',  'ACB',         '8201110005'),
  (13, 2,    'Hoang Thi Yen',      '0901111010', '55 Nguyen Dinh Chieu, Q3, TP.HCM',     '079201010010', 'VCB',  'Vietcombank', '8201110006'),
  (14, 2,    'Ly Minh Tuan',       '0901111011', '66 Vo Van Tan, Q3, TP.HCM',            '079201010011', 'MB',   'MB Bank',     '8201110007'),
  (15, 2,    'Cao Thi Diem',       '0901111012', '77 No Trang Long, BT, TP.HCM',         '079201010012', 'TCB',  'Techcombank', '8201110008'),
  (16, 1,    'Phan Van An',        '0901111013', '88 Dinh Bo Linh, BT, TP.HCM',          '079201010013', 'VCB',  'Vietcombank', NULL),
  (17, 1,    'Dinh Thi Bich',      '0901111014', '99 Bach Dang, Binh Thanh, TP.HCM',     '079201010014', 'ACB',  'ACB',         NULL),
  (18, 1,    'To Minh Cuong',      '0901111015', '10 Xo Viet Nghe Tinh, BT, TP.HCM',     '079201010015', 'BIDV', 'BIDV',        NULL),
  (19, 1,    'Nguyen Thi Dung',    '0901111016', '21 Phan Van Tri, GV, TP.HCM',          '079201010016', 'VCB',  'Vietcombank', NULL),
  (20, 1,    'Luu Van Em',         '0901111017', '32 Le Quang Dinh, BT, TP.HCM',         '079201010017', 'TCB',  'Techcombank', NULL),
  (21, 2,    'Mai Thi Phuong',     '0901111018', '43 Nguyen Xi, BT, TP.HCM',             '079201010018', 'MB',   'MB Bank',     NULL),
  (22, 2,    'Duong Van Quan',     '0901111019', '54 Bui Dinh Tuy, BT, TP.HCM',          '079201010019', 'VCB',  'Vietcombank', NULL),
  (23, 2,    'Huynh Thi Ry',       '0901111020', '65 Chu Van An, BT, TP.HCM',            '079201010020', 'ACB',  'ACB',         NULL),
  (24, 2,    'Tran Van Son',       '0901111021', '76 Ung Van Khiem, BT, TP.HCM',         '079201010021', 'TCB',  'Techcombank', NULL),
  (25, 2,    'Vo Thi Tam',         '0901111022', '87 Pham Van Dong, GV, TP.HCM',         '079201010022', 'VCB',  'Vietcombank', NULL);

UPDATE teams SET leader_member_id = 6 WHERE team_id = 1;
UPDATE teams SET leader_member_id = 7 WHERE team_id = 2;

-- =========================
-- E) TOPICS
-- =========================
INSERT INTO topics (topic_name, description, is_active) VALUES
  ('Drone & UAV',         'Thiet ke, lap trinh va van hanh may bay khong nguoi lai',             true),
  ('Lap trinh Drone',     'Mission Planner, ArduPilot, Tello SDK, bay tu dong',                  true),
  ('An toan bay',         'Quy trinh an toan, quy dinh phap luat UAV tai Viet Nam',              true),
  ('Canh tay Robot',      'Lap trinh va dieu khien canh tay robot cong nghiep va giao duc',      true),
  ('Dong hoc Robot',      'Forward/Inverse Kinematics, quy dao chuyen dong canh tay robot',      true),
  ('Lap trinh ROS',       'Robot Operating System: nodes, topics, services, URDF',               true),
  ('Dien tu & Nhung',     'Vi dieu khien, PWM, giao tiep UART/I2C/SPI cho robot',               true),
  ('Xu ly hinh anh',      'Computer Vision, OpenCV ung dung trong robot va drone',               true),
  ('Lap trinh Python',    'Python nen tang cho dieu khien robot, xu ly du lieu sensor',          true),
  ('Thiet ke 3D',         'Fusion 360, thiet ke phu kien drone va linh kien canh tay robot',    true);

-- =========================
-- F) SKILLS
-- =========================
INSERT INTO skills (skill_name, description, is_active) VALUES
  ('Lap trinh Python',          'Python cho dieu khien robot, xu ly du lieu, API',             true),
  ('Lap trinh C/C++ nhung',     'Vi dieu khien Arduino, STM32, ESP32',                         true),
  ('Lap trinh ROS/ROS2',        'Robot Operating System, pub/sub, service, action',            true),
  ('Dieu khien Drone Tello SDK','Tello EDU SDK Python, bay tu dong theo lo trinh',             true),
  ('Mission Planner/ArduPilot', 'Lap trinh autopilot, waypoint, failsafe cho drone',           true),
  ('Lai drone FPV thu cong',    'Ky nang dieu khien drone tay bang remote controller',         true),
  ('Kinematics canh tay robot', 'Forward/Inverse kinematics, Denavit-Hartenberg',              true),
  ('Lap trinh Dobot/uArm',      'SDK Dobot Magician, uArm Swift Pro, pick-and-place',          true),
  ('Computer Vision & OpenCV',  'Nhan dien vat the, tracking, xu ly anh realtime',             true),
  ('Thiet ke mach dien tu',     'KiCad, han mach PCB, doc schematic',                          true),
  ('Thiet ke 3D (Fusion 360)',  'Mo hinh 3D phu kien drone, khop canh tay robot',              true),
  ('Bao tri drone & thiet bi',  'Kiem tra, sua chua canh quat, ESC, pin LiPo',                 true),
  ('Thuyet trinh ky thuat',     'Trinh bay du an STEM truoc hoc sinh va giao vien',            true),
  ('Quan ly lop hoc STEM',      'To chuc, quan ly hoc sinh trong moi truong thuc hanh',        true),
  ('Van hanh thiet bi an toan', 'An toan khi van hanh drone, robot trong khong gian kin/mo',   true);

-- =========================
-- G) MEMBER_SKILLS
-- =========================
INSERT INTO member_skills (member_id, skill_id, is_active) VALUES
  (6,  4, true),(6,  5, true),(6,  6, true),(6, 13, true),(6, 14, true),
  (7,  7, true),(7,  8, true),(7,  3, true),(7, 13, true),(7, 14, true),
  (8,  1, true),(8,  4, true),(8,  9, true),(8, 15, true),
  (9,  5, true),(9,  6, true),(9, 12, true),(9, 15, true),
  (10, 1, true),(10, 9, true),(10,11, true),(10,13, true),
  (11, 2, true),(11,10, true),(11,15, true),
  (12, 1, true),(12, 7, true),(12, 8, true),(12,13, true),
  (13, 3, true),(13, 7, true),(13, 9, true),(13,14, true),
  (14, 1, true),(14, 2, true),(14, 8, true),(14,15, true),
  (15, 3, true),(15,11, true),(15,13, true),
  (16, 4, true),(16, 6, true),(16,15, true),
  (17, 1, true),(17, 4, true),(17,14, true),
  (18, 5, true),(18,12, true),(18,15, true),
  (19, 6, true),(19, 9, true),(19,14, true),
  (20, 2, true),(20,10, true),(20,15, true),
  (21, 8, true),(21, 1, true),(21,15, true),
  (22, 7, true),(22, 2, true),(22,14, true),
  (23, 3, true),(23, 9, true),(23,15, true),
  (24, 8, true),(24,11, true),(24,14, true),
  (25, 1, true),(25, 3, true),(25,15, true);

-- =========================
-- H) TEAM_TOPICS
-- =========================
INSERT INTO team_topics (team_id, topic_id, is_active) VALUES
  (1,1,true),(1,2,true),(1,3,true),(1,8,true),(1,9,true),
  (2,4,true),(2,5,true),(2,6,true),(2,7,true),(2,8,true);

-- =========================
-- I) COURSES
-- =========================
INSERT INTO courses (course_code, course_name, description, is_active) VALUES
  ('CRS-DRONE-BAS', 'Drone Co Ban',             'Khoa nhap mon drone: ly thuyet bay, an toan, thuc hanh dieu khien tay.', true),
  ('CRS-DRONE-ADV', 'Drone Lap Trinh Nang Cao', 'Lap trinh drone tu dong: Tello SDK, ArduPilot, Mission Planner.',        true),
  ('CRS-ARM-BAS',   'Canh Tay Robot Co Ban',    'Nhap mon canh tay robot: cau truc, kinematics, lap trinh co ban.',       true),
  ('CRS-ARM-ADV',   'Canh Tay Robot Nang Cao',  'ROS, pick-and-place nang cao, Computer Vision tich hop robot.',          true),
  ('CRS-STEM-CAMP', 'STEM Summer Camp',          'Chuong trinh trai nghiem 5 ngay: drone + canh tay robot ket hop.',      true);

-- =========================
-- J) SUBJECTS
-- =========================
INSERT INTO subjects (subject_code, subject_name, is_active, description, topic_id) VALUES
  ('SUB-D01','Co ban ve Drone',            true,'Nguyen ly bay, cau tao drone, quy dinh bay tai Viet Nam.',                   1),
  ('SUB-D02','Thuc hanh bay an toan',      true,'Bay thu indoor co luoi bao ve, quy trinh khoi dong va ha canh.',             3),
  ('SUB-D03','Lap trinh Drone Tello SDK',  true,'Python + Tello SDK: takeoff/land, bay theo toa do, vong lap.',               2),
  ('SUB-D04','Mission Planner & Waypoints',true,'ArduPilot, thiet lap waypoint, failsafe, giam sat telemetry.',               2),
  ('SUB-D05','Drone va Computer Vision',   true,'OpenCV + drone: nhan dien vat the, tracking mau sac, landing tu dong.',      8),
  ('SUB-A01','Gioi thieu Canh Tay Robot',  true,'Cau truc DOF, cac loai khop, ung dung cong nghiep va giao duc.',             4),
  ('SUB-A02','Kinematics Co Ban',          true,'Forward kinematics, Denavit-Hartenberg, tinh toan tu the end-effector.',     5),
  ('SUB-A03','Lap trinh Dobot Magician',   true,'Dobot SDK Python, pick-and-place co ban, teaching mode.',                    4),
  ('SUB-A04','ROS cho Canh Tay Robot',     true,'ROS nodes, MoveIt! planning, dieu khien canh tay qua ROS topics.',          6),
  ('SUB-A05','Computer Vision cho Robot',  true,'OpenCV nhan dien vat the, tich hop camera voi canh tay robot.',              8);

-- =========================
-- K) COURSE_SUBJECTS
-- =========================
INSERT INTO course_subjects (course_id, subject_id, is_active) VALUES
  (1,1,true),(1,2,true),
  (2,3,true),(2,4,true),(2,5,true),
  (3,6,true),(3,7,true),(3,8,true),
  (4,8,true),(4,9,true),(4,10,true),
  (5,1,true),(5,3,true),(5,6,true),(5,8,true);

-- =========================
-- L) SUBJECT_SKILLS
-- =========================
INSERT INTO subject_skills (subject_id, skill_id, is_active) VALUES
  (1,15,true),(1,6,true),(2,6,true),(2,15,true),
  (3,4,true),(3,1,true),(4,5,true),(4,1,true),
  (5,9,true),(5,4,true),(6,7,true),(6,13,true),
  (7,7,true),(7,1,true),(8,8,true),(8,1,true),
  (9,3,true),(9,8,true),(10,9,true),(10,8,true);

-- =========================
-- M) EVENTS
-- =========================
INSERT INTO events (event_code, event_name, is_active, description) VALUES
  ('EVT-DRONECON-2026','Drone Racing & Show 2026', true,'Cuoc thi drone racing va bieu dien doi hinh cho hoc sinh THPT toan TP.HCM.'),
  ('EVT-ARMBOT-2026',  'Robot Arm Challenge 2026', true,'Cuoc thi lap trinh canh tay robot: pick-and-place chinh xac nhat.'),
  ('EVT-STEMFEST-2026','STEM Festival 2026',        true,'Le hoi STEM cuoi nam: trien lam drone va robot, trao giai sang tao.');

-- =========================
-- N) SUBJECT_SESSIONS
-- =========================
INSERT INTO subject_sessions (title, description, subject_id, duration, session_no) VALUES
  ('Drone CB - B1: Ly thuyet & Quy dinh',   'Nguyen ly bay, cau tao drone, quy dinh phap luat UAV tai VN',       1,'2 hours',1),
  ('Drone CB - B2: Nhan biet linh kien',     'Thao lap, nhan biet ESC, motor, canh quat, pin LiPo',               1,'2 hours',2),
  ('Bay An Toan - B1: Khoi dong & Ha canh', 'Quy trinh preflight check, takeoff/landing trong san luoi',          2,'2 hours',1),
  ('Bay An Toan - B2: Bay dieu khien tay',  'Dieu khien RC: hover, di chuyen 4 huong, xoay yaw',                  2,'2 hours',2),
  ('Bay An Toan - B3: Mini thu thach',       'Bay qua chuong ngai vat trong san, mini competition',                2,'2 hours',3),
  ('Tello SDK - B1: Ket noi & Lenh co ban', 'Cai moi truong Python, ket noi WiFi Tello, takeoff/land/flip',       3,'2 hours',1),
  ('Tello SDK - B2: Bay theo toa do',        'Lenh move_forward, rotate_cw, fly hinh vuong/tam giac',             3,'2 hours',2),
  ('Tello SDK - B3: Du an bay tu dong',      'Hoc sinh lap trinh drone bay theo lo trinh tu chon',                 3,'2 hours',3),
  ('ArmBot - B1: Gioi thieu DOF',           'Cac loai khop, DOF, ung dung thuc te trong cong nghiep',             6,'2 hours',1),
  ('ArmBot - B2: Demo & Thao lap',          'Thao lap Dobot Magician, nhan biet cac bo phan',                     6,'2 hours',2),
  ('Dobot SDK - B1: Teaching Mode',         'Cai SDK, ket noi Dobot, day vi tri bang teaching mode',              8,'2 hours',1),
  ('Dobot SDK - B2: Pick-and-Place',        'Lap trinh Python gap vat tu vi tri A den B, loop tu dong',            8,'2 hours',2),
  ('Dobot SDK - B3: Du an sort vat',        'Hoc sinh thiet ke bai toan sap xep vat theo mau sac',                8,'2 hours',3),
  ('ROS - B1: Nodes & Topics',              'ROS nodes, topic pub/sub, roslaunch co ban',                          9,'2 hours',1),
  ('ROS - B2: MoveIt! Planning',            'Lap trinh MoveIt! dieu khien canh tay 6DOF',                          9,'2 hours',2),
  ('Mission Planner - B1: Cai dat & Giao dien',
   'Cai dat Mission Planner, ket noi Pixhawk/ArduPilot qua USB, kham pha giao dien chinh',
   4, '2 hours', 1),

  ('Mission Planner - B2: Thiet lap Waypoint',
   'Tao va cai dat waypoint tren ban do, cau hinh toc do va do cao cho tung diem',
   4, '2 hours', 2),

  ('Mission Planner - B3: Failsafe & Giam sat',
   'Cau hinh failsafe (RTL, Land), theo doi telemetry, phan tich log sau khi bay',
   4, '2 hours', 3),

-- SUB-D05: Drone va Computer Vision (subject_id=5)
  ('CV Drone - B1: OpenCV Co Ban',
   'Cai dat OpenCV, xu ly anh: doc mau, threshold, phat hien bien Canny',
   5, '2 hours', 1),

  ('CV Drone - B2: Nhan dien & Tracking',
   'Phat hien vat the theo mau sac (HSV masking), tracking doi tuong bang camshift/KCF',
   5, '2 hours', 2),

  ('CV Drone - B3: Tich hop voi Drone',
   'Ket noi camera drone, xu ly frame realtime, dieu khien drone theo doi tuong nhan dien',
   5, '2 hours', 3),

-- SUB-A02: Kinematics Co Ban (subject_id=7)
  ('Kinematics - B1: Forward Kinematics',
   'Bieu dien Denavit-Hartenberg (D-H), tinh toa do end-effector tu goc khop',
   7, '2 hours', 1),

  ('Kinematics - B2: Inverse Kinematics',
   'Phuong phap giai IK bang hinh hoc va so (Jacobian), tinh toan goc khop tu vi tri dich',
   7, '2 hours', 2),

  ('Kinematics - B3: Thuc hanh tren Dobot',
   'Ung dung FK/IK tren Dobot Magician: nhap toa do, kiem chung ket qua thuc te',
   7, '2 hours', 3),

-- SUB-A05: Computer Vision cho Robot (subject_id=10)
  ('CV Robot - B1: Nhan dien vat the',
   'OpenCV + Python: phat hien contour, nhan dien hinh dang va mau sac vat the tren bang chuyen',
   10, '2 hours', 1),

  ('CV Robot - B2: Tinh toa do vat the',
   'Tinh toa do trung tam vat the tu toa do pixel, chuyen sang toa do thuc qua calibration',
   10, '2 hours', 2),

  ('CV Robot - B3: Tich hop canh tay robot',
   'Truyen toa do tu OpenCV sang Dobot/uArm, hoan thien he thong pick-and-place tu dong theo camera',
   10, '2 hours', 3);

-- =========================
-- O) EVENT_SESSIONS
-- =========================
INSERT INTO event_sessions (title, description, event_id, duration, session_no) VALUES
  ('Drone Con - Khai mac',              'Gioi thieu luat thi dua drone racing, check-in doi thi',             1,'1 hour', 1),
  ('Drone Con - Vong loai',             'Cac doi dua drone qua cong, tinh gio vong loai',                    1,'3 hours',2),
  ('Drone Con - Chung ket & Trao giai', 'Top 6 chung ket, bieu dien doi hinh drone show, trao giai',         1,'2 hours',3),
  ('Robot Arm - Khai mac',              'Gioi thieu luat thi: gap vat theo mau, thoi gian, chinh xac',       2,'1 hour', 1),
  ('Robot Arm - Vong loai',             'Cac doi lap trinh canh tay robot hoan thanh thu thach gap vat',      2,'3 hours',2),
  ('Robot Arm - Chung ket & Trao giai', 'Top 6 chung ket, trao giai nhat nhi ba va giai sang tao',            2,'2 hours',3),
  ('STEM Fest - Trien lam Drone',       'Hoc sinh trung bay du an drone, demo bay tu dong',                  3,'2 hours',1),
  ('STEM Fest - Trien lam Robot Arm',   'Hoc sinh trung bay canh tay robot, demo pick-and-place thong minh', 3,'2 hours',2);

INSERT INTO event_session_topics (event_session_id, topic_id, is_active) VALUES
  (1,1,true),(2,1,true),(2,2,true),(3,1,true),
  (4,4,true),(5,4,true),(5,6,true),(6,4,true),
  (7,1,true),(7,2,true),(8,4,true),(8,6,true);

INSERT INTO event_session_skills (event_session_id, skill_id, is_active) VALUES
  (2,6,true),(2,4,true),(3,6,true),(3,15,true),
  (5,8,true),(5,1,true),(6,8,true),(6,13,true),
  (7,4,true),(7,9,true),(8,8,true),(8,9,true);

-- =========================
-- P) CATEGORIES & EQUIPMENT
-- equipment status: 1=AVAILABLE, 2=BORROWED, 3=DAMAGED, 4=LOST, 5=UNAVAILABLE
-- eq_id: 1=Tello#1, 2=Tello#2, 3=Tello#3, 4=Tello#4
--        5=Race#1, 6=Race#2(unavail), 7=Race#3
--        8=Dobot#1, 9=Dobot#2, 10=Dobot#3(borrowed), 11=uArm#1, 12=uArm#2(damaged)
--        13=RPi#1, 14=RPi#2(lost), 15=Arduino#1
--        16=Bat#1, 17=Bat#2, 18=Charger, 19=TV#1, 20=TV#2
-- =========================
INSERT INTO categories (category_name, description) VALUES
  ('Drone & UAV',          'May bay khong nguoi lai phuc vu khoa hoc va su kien'),
  ('Canh tay Robot',       'Canh tay robot cong nghiep va giao duc'),
  ('Thiet bi Dien tu',     'Arduino, Raspberry Pi, cam bien va linh kien dien tu'),
  ('Phu kien Drone',       'Pin LiPo, canh quat, ESC, sac drone'),
  ('Thiet bi Trinh chieu', 'Man hinh, may chieu, smart TV cho phong hoc STEM');

INSERT INTO equipment (category_id, sponsored_by, equipment_name, equipment_code, handover_minute, status, description, img_link) VALUES
  (1,'DJI Vietnam',     'DJI Tello EDU #1',          'EQ-TELLO-001','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Drone DJI Tello EDU lap trinh Python SDK',          NULL),
  (1,'DJI Vietnam',     'DJI Tello EDU #2',          'EQ-TELLO-002','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Drone DJI Tello EDU - chiec so 2',                  NULL),
  (1,'DJI Vietnam',     'DJI Tello EDU #3',          'EQ-TELLO-003','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Drone DJI Tello EDU - chiec so 3',                  NULL),
  (1,'DJI Vietnam',     'DJI Tello EDU #4',          'EQ-TELLO-004','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Drone DJI Tello EDU - chiec so 4',                  NULL),
  (1,'FSTEM Foundation','Drone dua Eachine E010 #1', 'EQ-RACE-001', 'https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Drone dua mini cho hoc sinh moi hoc dieu khien tay',NULL),
  (1,'FSTEM Foundation','Drone dua Eachine E010 #2', 'EQ-RACE-002', 'https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',5,'Dang bao tri, khong su dung duoc',                  NULL),
  (1,'FSTEM Foundation','Drone dua Eachine E010 #3', 'EQ-RACE-003', 'https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Drone dua mini - chiec so 3',                       NULL),
  (2,'ABB Vietnam',     'Dobot Magician #1',          'EQ-DOBOT-001','https://website-assets.studocu.com/img/document_thumbnails/8b099a2cd7f95ab35c1ec611a4c89a2c/thumb_1200_1553.png',1,'Dobot Magician 4DOF, chinh xac 0.2mm',             NULL),
  (2,'ABB Vietnam',     'Dobot Magician #2',          'EQ-DOBOT-002','https://website-assets.studocu.com/img/document_thumbnails/8b099a2cd7f95ab35c1ec611a4c89a2c/thumb_1200_1553.png',1,'Dobot Magician - chiec so 2',                      NULL),
  (2,'ABB Vietnam',     'Dobot Magician #3',          'EQ-DOBOT-003','https://website-assets.studocu.com/img/document_thumbnails/8b099a2cd7f95ab35c1ec611a4c89a2c/thumb_1200_1553.png',2,'Dang cho muon - chua tra',                         NULL),
  (2,'ABB Vietnam',     'uArm Swift Pro #1',          'EQ-UARM-001', 'https://website-assets.studocu.com/img/document_thumbnails/8b099a2cd7f95ab35c1ec611a4c89a2c/thumb_1200_1553.png',1,'Canh tay robot 4DOF uArm Swift Pro',               NULL),
  (2,'ABB Vietnam',     'uArm Swift Pro #2',          'EQ-UARM-002', 'https://website-assets.studocu.com/img/document_thumbnails/8b099a2cd7f95ab35c1ec611a4c89a2c/thumb_1200_1553.png',3,'Bi hu sau su co - dang cho sua chua',              NULL),
  (3,'FSTEM Foundation','Raspberry Pi 4B 8GB #1',     'EQ-RPI-001',  'https://f.hoatieu.vn/data/image/2021/02/01/mau-bien-ban-ban-giao-may-moc-thiet-bi-1.png',1,'Raspberry Pi 4B 8GB, SD 64GB, case tan nhiet',    NULL),
  (3,'FSTEM Foundation','Raspberry Pi 4B 8GB #2',     'EQ-RPI-002',  'https://f.hoatieu.vn/data/image/2021/02/01/mau-bien-ban-ban-giao-may-moc-thiet-bi-1.png',4,'Da bao cao mat - qua han tra 12 ngay',            NULL),
  (3,'FSTEM Foundation','Arduino Kit #1',              'EQ-ARD-001',  'https://thiquocgia.vn/wp-content/uploads/mau-bien-ban-ban-giao-vat-tu-thiet-bi-day-hoc.jpg',1,'Arduino UNO R3 + cam bien 37 mon + breadboard',  NULL),
  (4,'DJI Vietnam',     'Pin LiPo Tello 1100mAh #1',  'EQ-BAT-001',  'https://thiquocgia.vn/wp-content/uploads/mau-bien-ban-ban-giao-vat-tu-thiet-bi-day-hoc.jpg', 1,'Pin du phong cho DJI Tello EDU',                  NULL),
  (4,'DJI Vietnam',     'Pin LiPo Tello 1100mAh #2',  'EQ-BAT-002',  'https://thiquocgia.vn/wp-content/uploads/mau-bien-ban-ban-giao-vat-tu-thiet-bi-day-hoc.jpg', 1,'Pin du phong Tello - chiec so 2',                 NULL),
  (4,'DJI Vietnam',     'Sac da nang Tello (4 cong)', 'EQ-CHG-001',  'https://thiquocgia.vn/wp-content/uploads/mau-bien-ban-ban-giao-vat-tu-thiet-bi-day-hoc.jpg', 1,'Sac 4 pin Tello dong thoi',                       NULL),
  (5,'Samsung Vietnam', 'Smart TV Samsung 65in #1',   'EQ-TV-001',   'https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Smart TV 65 inch 4K phong hoc STEM A',             NULL),
  (5,'Samsung Vietnam', 'Smart TV Samsung 65in #2',   'EQ-TV-002',   'https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Smart TV 65 inch 4K phong hoc STEM B',             NULL);

-- =========================================================
-- Q) REQUESTS
-- =========================================================
-- Ngày hiện tại: 29/03/2026 (thứ Ba)
--
-- REQ-001 (id=1): COMPLETED   | PC1 | CRS-DRONE-BAS  | 3 sessions, all COMPLETED        | 10-19/03
-- REQ-002 (id=2): CANCELLED   | PC2 | CRS-ARM-BAS    | Manager cancel sau Published      | sessions 17-25/03
-- REQ-003 (id=3): PUBLISHED   | PC1 | CRS-DRONE-ADV  | 3 sessions ASSIGNED              | 26-05/04
--   └─ session 3 (id=8): 2 TEAM cùng phụ trách
-- REQ-004 (id=4): ASSIGNING   | PC2 | CRS-ARM-ADV    | s1=ASSIGNING, s2=ASSIGN_REJECTED | 27-04/04
-- REQ-005 (id=5): APPROVED    | PC1 | CRS-ARM-BAS    | Sessions APPROVED, TL chưa phân  | 02/04-01/04
-- REQ-006 (id=6): ASSIGNING   | PC2 | CRS-DRONE-BAS  | session 1 ONGOING hôm nay 01/04  | 29/03-02/04
-- REQ-007 (id=7): PENDING     | PC1 | CRS-STEM-CAMP  | Reject Lần 1+2, PC sửa → Pending | sessions 07-09/04
-- REQ-008 (id=8): PENDING     | PC2 | EVT-DRONECON   | Vừa tạo, chưa duyệt              | 15/04
-- REQ-009 (id=9): COMPLETED   | PC1 | CRS-DRONE-ADV  | 2 COMPLETED + 1 CANCELLED        | 10-19/03
-- =========================================================
INSERT INTO requests (
  program_coordinator_id, subject_id, course_id, event_id,
  start_date, sessions_required, request_code, request_name,
  customer_name, note, reason, status,
  approved_at, approved_by_member_id,
  created_at, updated_at
) VALUES
  -- REQ-001: COMPLETED
  (4, NULL, 1, NULL, '2026-03-18', 3,
   'REQ-2026-001','Drone Co Ban - THPT Le Quy Don','THPT Le Quy Don Q3',
   'Hoc sinh lop 10-11, chua co kinh nghiem fly drone.',
   NULL, 6,
   '2026-03-13 09:00:00', 1,
   '2026-03-11 10:00:00', '2026-03-22 11:00:00'),

  -- REQ-002: CANCELLED
  (5, NULL, 3, NULL, '2026-03-25', 2,
   'REQ-2026-002','ArmBot Co Ban - THPT Tran Dai Nghia','THPT Tran Dai Nghia',
   'Lop chuyen ly, muon hoc robot arm va kinematics.',
   'Manager huy do truong yeu cau doi lich sang thang 4.', 7,
   '2026-03-18 10:00:00', 1,
   '2026-03-16 09:00:00', '2026-03-27 15:00:00'),

  -- REQ-003: PUBLISHED (status=5)
  (4, NULL, 2, NULL, '2026-04-03', 3,
   'REQ-2026-003','Drone Lap Trinh - THPT Nguyen Thi Minh Khai','THPT Nguyen Thi Minh Khai',
   'Hoc sinh chuyen Toan-Tin, da biet Python co ban.',
   NULL, 5,
   '2026-03-25 09:00:00', 1,
   '2026-03-22 14:00:00', '2026-03-30 10:00:00'),

  -- REQ-004: ASSIGNING (status=4)
  (5, NULL, 4, NULL, '2026-04-04', 2,
   'REQ-2026-004','ArmBot Nang Cao - THPT Gia Dinh','THPT Gia Dinh',
   'Hoc sinh da hoc khoa co ban, muon len ROS va CV.',
   NULL, 4,
   '2026-03-27 14:00:00', 1,
   '2026-03-25 10:00:00', '2026-03-31 10:00:00'),

  -- REQ-005: APPROVED (status=3) - sessions approved, chờ TL phân công
  (4, NULL, 3, NULL, '2026-04-05', 2,
   'REQ-2026-005','ArmBot Co Ban - THCS Nguyen Du','THCS Nguyen Du',
   'Hoc sinh THCS, lan dau trai nghiem robot arm.',
   NULL, 3,
   '2026-03-30 09:00:00', 1,
   '2026-03-28 11:00:00', '2026-03-30 09:05:00'),

  -- REQ-006: ASSIGNING (status=4) - session 1 đang ONGOING hôm nay 01/04
  (5, NULL, 1, NULL, '2026-04-01', 2,
   'REQ-2026-006','Drone Co Ban - THPT Binh Thanh','THPT Binh Thanh',
   'Hoc sinh lop 10, can san thuc hanh drone trong nha.',
   NULL, 4,
   '2026-03-26 09:00:00', 1,
   '2026-03-24 14:00:00', '2026-04-01 08:05:00'),

  -- REQ-007: PENDING - bị Reject Lần 1+2, PC sửa → Pending
  (4, NULL, 5, NULL, '2026-04-15', 3,
   'REQ-2026-007','STEM Summer Camp 2026','Truong Quoc Te BIS',
   '40 hoc sinh, 5 ngay trai nghiem drone + robot arm. Da chinh sua lan 2: giam TA con 3 nguoi, doi lich sang 12/04.',
   E'Lần 1: Thoi gian to chuc trung voi lich noi bo FSTEM ngay 05/04/2026. Vui long doi sang tuan sau.\nLần 2: So luong TA yeu cau (5 nguoi) vuot qua kha nang cung ung hien tai. Vui long giam xuong con 3 nguoi.',
   1,
   NULL, NULL,
   '2026-03-13 09:00:00', '2026-04-01 09:00:00'),

  -- REQ-008: PENDING - vừa tạo hôm nay
  (5, NULL, NULL, 1, '2026-04-23', 1,
   'REQ-2026-008','Drone Racing & Show 2026','FSTEM Internal Event',
   'To chuc thi drone racing noi bo thang 4/2026. Du kien 20 doi tham gia.',
   NULL, 1,
   NULL, NULL,
   '2026-04-01 08:30:00', '2026-04-01 08:30:00'),

  -- REQ-009: COMPLETED - 2 sessions COMPLETED + 1 session CANCELLED
  (4, NULL, 2, NULL, '2026-03-18', 3,
   'REQ-2026-009','Drone SDK - THPT Phan Dang Luu','THPT Phan Dang Luu',
   'Lop chuyen tin, da co nen Python. Session 3 bi huy do truong co su kien.',
   NULL, 6,
   '2026-03-13 14:00:00', 1,
   '2026-03-11 14:00:00', '2026-03-25 16:00:00');

-- =========================================================
-- R) SESSIONS
-- session status: 1=PENDING, 2=APPROVED, 3=REJECTED, 4=ASSIGNING,
--                 5=ASSIGNMENT_REJECTED, 6=ASSIGNED, 7=CANCELLED, 8=ONGOING, 9=COMPLETED
--
-- REQ-001 (id=1): s1=1(COMP), s2=2(COMP), s3=3(COMP)
-- REQ-002 (id=2): s1=4(CANC), s2=5(CANC)
-- REQ-003 (id=3): s1=6(ASGD), s2=7(ASGD), s3=8(ASGD, 2team)
-- REQ-004 (id=4): s1=9(ASGNING), s2=10(ASGN_REJ)
-- REQ-005 (id=5): s1=11(APPR), s2=12(APPR)
-- REQ-006 (id=6): s1=13(ONGOING), s2=14(ASGD)
-- REQ-007 (id=7): s1=15(PEND), s2=16(PEND), s3=17(PEND)
-- REQ-008 (id=8): s1=18(PEND)
-- REQ-009 (id=9): s1=19(COMP), s2=20(COMP), s3=21(CANC)
-- =========================================================
INSERT INTO sessions (
  request_id, session_no, start_at, end_at,
  notes, status, subject_session_id, event_session_id,
  teachers_required, tas_required,
  location, is_online, created_at, updated_at
) VALUES
  -- === REQ-001: 3 sessions COMPLETED (15/03, 17/03, 19/03) ===
  (1,1,'2026-03-18 08:00:00','2026-03-18 10:00:00',
   'Buoi khai giang, gioi thieu drone va quy dinh bay',9,
   1,NULL,1,1,'THPT Le Quy Don - Phong STEM 101',false,
   '2026-03-13 09:00:00','2026-03-18 10:05:00'),

  (1,2,'2026-03-20 08:00:00','2026-03-20 10:00:00',
   'Nhan biet linh kien, thao lap drone',9,
   2,NULL,1,1,'THPT Le Quy Don - Phong STEM 101',false,
   '2026-03-13 09:00:00','2026-03-20 10:05:00'),

  (1,3,'2026-03-22 08:00:00','2026-03-22 10:00:00',
   'Preflight check, bay an toan indoor',9,
   3,NULL,1,1,'THPT Le Quy Don - San the duc',false,
   '2026-03-13 09:00:00','2026-03-22 10:05:00'),

  -- === REQ-002: 2 sessions CANCELLED (đã Assigned trước khi cancel 29/03) ===
  (2,1,'2026-03-25 08:00:00','2026-03-25 10:00:00',
   'Gioi thieu canh tay robot, DOF',7,
   9,NULL,1,1,'THPT Tran Dai Nghia - Phong Ly thuyet',false,
   '2026-03-16 09:00:00','2026-03-27 15:00:00'),

  (2,2,'2026-03-28 08:00:00','2026-03-28 10:00:00',
   'Thao lap Dobot, nhan biet bo phan',7,
   10,NULL,1,1,'THPT Tran Dai Nghia - Phong Ly thuyet',false,
   '2026-03-16 09:00:00','2026-03-27 15:00:00'),

  -- === REQ-003: 3 sessions ASSIGNED (31/03, 02/04, 05/04) ===
  (3,1,'2026-04-03 13:30:00','2026-04-03 15:30:00',
   'Ket noi Tello SDK, lenh co ban Python',6,
   6,NULL,1,1,'THPT Nguyen Thi Minh Khai - Lab 203',false,
   '2026-03-22 14:00:00','2026-03-30 10:00:00'),

  (3,2,'2026-04-05 13:30:00','2026-04-05 15:30:00',
   'Bay theo toa do, lap trinh vong lap',6,
   7,NULL,1,1,'THPT Nguyen Thi Minh Khai - Lab 203',false,
   '2026-03-22 14:00:00','2026-03-30 10:00:00'),

  -- session_id=8: 2 TEAM (Drone 1T+1TA, ArmBot 1T+1TA)
  (3,3,'2026-04-08 13:30:00','2026-04-08 15:30:00',
   'Du an drone tu dong - bai cuoi khoa, 2 team ho tro',6,
   8,NULL,2,2,'THPT Nguyen Thi Minh Khai - Lab 203',false,
   '2026-03-22 14:00:00','2026-03-30 10:00:00'),

  -- === REQ-004: s1=ASSIGNING, s2=ASSIGNMENT_REJECTED ===
  (4,1,'2026-04-04 08:00:00','2026-04-04 10:00:00',
   'Dobot pick-and-place Python SDK',4,
   11,NULL,1,1,'THPT Gia Dinh - Phong Thuc hanh',false,
   '2026-03-25 10:00:00','2026-03-31 10:00:00'),

  (4,2,'2026-04-07 08:00:00','2026-04-07 10:00:00',
   'ROS nodes, topic pub/sub cho arm robot',5,
   14,NULL,1,1,'THPT Gia Dinh - Phong Thuc hanh',false,
   '2026-03-25 10:00:00','2026-03-31 10:00:00'),

  -- === REQ-005: 2 sessions APPROVED (chưa phân công) ===
  (5,1,'2026-04-05 08:00:00','2026-04-05 10:00:00',
   'Gioi thieu canh tay robot, cac loai khop',2,
   9,NULL,1,1,'THCS Nguyen Du - Phong Khoa hoc',false,
   '2026-03-28 11:00:00','2026-03-30 09:05:00'),

  (5,2,'2026-04-09 08:00:00','2026-04-09 10:00:00',
   'Thao lap Dobot Magician, teaching mode',2,
   11,NULL,1,1,'THCS Nguyen Du - Phong Khoa hoc',false,
   '2026-03-28 11:00:00','2026-03-30 09:05:00'),

  -- === REQ-006: s1=ONGOING (hôm nay 01/04), s2=ASSIGNED ===
  (6,1,'2026-04-01 08:00:00','2026-04-01 10:00:00',
   'Buoi khai giang Drone CB tai Binh Thanh - dang dien ra',8,
   1,NULL,1,1,'THPT Binh Thanh - Phong Tin hoc 101',false,
   '2026-03-24 14:00:00','2026-04-01 08:05:00'),

  (6,2,'2026-04-04 08:00:00','2026-04-04 10:00:00',
   'Nhan biet linh kien drone, thao lap thu',6,
   2,NULL,1,1,'THPT Binh Thanh - Phong Tin hoc 101',false,
   '2026-03-24 14:00:00','2026-03-30 10:00:00'),

  -- === REQ-007: 3 sessions PENDING (request bị reject → pending lại) ===
  (7,1,'2026-04-15 08:00:00','2026-04-15 10:00:00',
   'Drone CB + ArmBot intro cho STEM Camp',1,
   1,NULL,1,3,'Truong Quoc Te BIS - Hall A',false,
   '2026-03-13 09:00:00','2026-04-01 09:00:00'),

  (7,2,'2026-04-16 08:00:00','2026-04-16 10:00:00',
   'Lap trinh Tello SDK co ban',1,
   6,NULL,1,3,'Truong Quoc Te BIS - Lab 1',false,
   '2026-03-13 09:00:00','2026-04-01 09:00:00'),

  (7,3,'2026-04-17 08:00:00','2026-04-17 10:00:00',
   'Robot Arm pick-and-place demo',1,
   11,NULL,1,3,'Truong Quoc Te BIS - Lab 2',false,
   '2026-03-13 09:00:00','2026-04-01 09:00:00'),

  -- === REQ-008: 1 session PENDING (vừa tạo) ===
  (8,1,'2026-04-23 07:00:00','2026-04-23 18:00:00',
   'Thi drone racing & show ca ngay',1,
   NULL,1,2,2,'FSTEM HQ - San ngoai troi',false,
   '2026-04-01 08:30:00','2026-04-01 08:30:00'),

  -- === REQ-009: s1=COMPLETED, s2=COMPLETED, s3=CANCELLED ===
  (9,1,'2026-03-18 13:30:00','2026-03-18 15:30:00',
   'Ket noi Tello SDK, lenh co ban',9,
   6,NULL,1,1,'THPT Phan Dang Luu - Lab STEM',false,
   '2026-03-13 14:00:00','2026-03-18 15:35:00'),

  (9,2,'2026-03-20 13:30:00','2026-03-20 15:30:00',
   'Bay theo toa do, lap trinh vong lap',9,
   7,NULL,1,1,'THPT Phan Dang Luu - Lab STEM',false,
   '2026-03-13 14:00:00','2026-03-20 15:35:00'),

  (9,3,'2026-03-25 13:30:00','2026-03-25 15:30:00',
   'Du an cuoi khoa bi huy do truong to chuc su kien rieng',7,
   8,NULL,1,1,'THPT Phan Dang Luu - Lab STEM',false,
   '2026-03-13 14:00:00','2026-03-24 10:00:00');

-- =========================================================
-- S) TEAM_SESSIONS
-- =========================================================
INSERT INTO team_sessions (team_id, session_id, teachers_required, tas_required) VALUES
  -- REQ-001: Team Drone
  (1,1,1,1),(1,2,1,1),(1,3,1,1),
  -- REQ-002: Team ArmBot
  (2,4,1,1),(2,5,1,1),
  -- REQ-003 s6,s7: Team Drone only; s8: BOTH teams
  (1,6,1,1),(1,7,1,1),
  (1,8,1,1),(2,8,1,1),
  -- REQ-004: Team ArmBot
  (2,9,1,1),(2,10,1,1),
  -- REQ-005: Team ArmBot
  (2,11,1,1),(2,12,1,1),
  -- REQ-006: Team Drone
  (1,13,1,1),(1,14,1,1),
  -- REQ-009: Team Drone
  (1,19,1,1),(1,20,1,1),(1,21,1,1);

-- =========================================================
-- T) RESERVATIONS & EQUIPMENT_RESERVATIONS
-- =========================================================
-- reservation_id:
--  1=REQ001-S1, 2=REQ001-S2, 3=REQ001-S3
--  4=REQ003-S6, 5=REQ003-S7, 6=REQ003-S8
--  7=REQ006-S13 (ONGOING), 8=REQ006-S14
--  9=REQ009-S19, 10=REQ009-S20
INSERT INTO reservations (created_by_member_id, start_at, end_at, created_at) VALUES
  (1,'2026-03-18 07:30:00','2026-03-18 10:30:00','2026-03-13 09:30:00'),   -- id=1
  (1,'2026-03-20 07:30:00','2026-03-20 10:30:00','2026-03-13 09:35:00'),   -- id=2
  (1,'2026-03-22 07:30:00','2026-03-22 10:30:00','2026-03-13 09:40:00'),   -- id=3
  (1,'2026-04-03 13:00:00','2026-04-03 16:00:00','2026-03-25 09:30:00'),   -- id=4
  (1,'2026-04-05 13:00:00','2026-04-05 16:00:00','2026-03-25 09:35:00'),   -- id=5
  (1,'2026-04-08 13:00:00','2026-04-08 16:00:00','2026-03-25 09:40:00'),   -- id=6
  (1,'2026-04-01 07:30:00','2026-04-01 10:30:00','2026-03-26 09:30:00'),   -- id=7 (ONGOING)
  (1,'2026-04-04 07:30:00','2026-04-04 10:30:00','2026-03-26 09:35:00'),   -- id=8
  (1,'2026-03-18 13:00:00','2026-03-18 16:00:00','2026-03-13 14:30:00'),   -- id=9
  (1,'2026-03-20 13:00:00','2026-03-20 16:00:00','2026-03-13 14:35:00');   -- id=10

INSERT INTO equipment_reservations (reservation_id, equipment_id, is_temporarily_cancelled) VALUES
  (1,1,false),(1,2,false),
  (2,1,false),(2,2,false),
  (3,1,false),
  (4,1,false),(4,2,false),
  (5,1,false),(5,2,false),
  (6,1,false),(6,2,false),(6,8,false),
  (7,3,false),(7,4,false),
  (8,3,false),(8,4,false),
  (9,1,false),(9,2,false),
  (10,1,false),(10,2,false);

-- Gắn reservation_id vào sessions
UPDATE sessions SET reservation_id = 1  WHERE session_id = 1;
UPDATE sessions SET reservation_id = 2  WHERE session_id = 2;
UPDATE sessions SET reservation_id = 3  WHERE session_id = 3;
UPDATE sessions SET reservation_id = 4  WHERE session_id = 6;
UPDATE sessions SET reservation_id = 5  WHERE session_id = 7;
UPDATE sessions SET reservation_id = 6  WHERE session_id = 8;
UPDATE sessions SET reservation_id = 7  WHERE session_id = 13;
UPDATE sessions SET reservation_id = 8  WHERE session_id = 14;
UPDATE sessions SET reservation_id = 9  WHERE session_id = 19;
UPDATE sessions SET reservation_id = 10 WHERE session_id = 20;

-- =========================================================
-- U) ASSIGNMENTS
-- =========================================================
-- assignment status: 1=PENDING, 2=APPROVED, 3=REJECTED, 4=CANCELLED
-- approved_by_member_id = Manager (member_id=1) - manager duyệt assignment
--
-- REQ-001 s1,s2,s3 (id=1,2,3): COMPLETED → assignments APPROVED
--   Teacher=Vu Hoang Long(8), TA=Phan Van An(16), assigned_by TL Drone(6)
-- REQ-002 s1,s2 (id=4,5): CANCELLED → assignments APPROVED (đã duyệt trước khi cancel)
--   Teacher=Trinh Van Nam(12), TA=Mai Thi Phuong(21), assigned_by TL ArmBot(7)
-- REQ-003 s6,s7 (id=6,7): ASSIGNED → assignments APPROVED
--   s6: Teacher=Vu Hoang Long(8), TA=Phan Van An(16), assigned_by TL Drone(6)
--   s7: Teacher=Dang Thi Mai(9), TA=Dinh Thi Bich(17), assigned_by TL Drone(6)
-- REQ-003 s8 (id=8): ASSIGNED → 2 team
--   Team Drone: Teacher=Bui Van Hung(10), TA=To Minh Cuong(18), assigned_by TL Drone(6)
--   Team ArmBot: Teacher=Hoang Thi Yen(13), TA=Duong Van Quan(22), assigned_by TL ArmBot(7)
-- REQ-004 s9 (id=9): ASSIGNING → assignments PENDING (TL phân, manager chưa duyệt)
--   Teacher=Ly Minh Tuan(14), TA=Huynh Thi Ry(23), assigned_by TL ArmBot(7)
-- REQ-004 s10 (id=10): ASSIGNMENT_REJECTED
--   Teacher=Cao Thi Diem(15): PENDING (TL vừa đổi lại sau reject)
--   TA old=Tran Van Son(24): REJECTED (lý do lịch xung đột)
--   TA new=Vo Thi Tam(25): PENDING (TL đổi sang)
-- REQ-005 s11,s12 (id=11,12): APPROVED → system tạo assignment PENDING, TL chưa phân
--   assigned_by_member_id = TL ArmBot(7), staff_member_id = NULL
-- REQ-006 s13 (id=13): ONGOING → assignments APPROVED
--   Teacher=Vu Hoang Long(8), TA=Phan Van An(16) (khác session REQ-003 về thời gian)
-- REQ-006 s14 (id=14): ASSIGNED → assignments APPROVED
--   Teacher=Dang Thi Mai(9), TA=Nguyen Thi Dung(19)
-- REQ-009 s19,s20 (id=19,20): COMPLETED → assignments APPROVED
--   Teacher=Bui Van Hung(10), TA=To Minh Cuong(18)
-- REQ-009 s21 (id=21): CANCELLED → assignment CANCELLED
-- =========================================================
INSERT INTO assignments (
  session_id, staff_member_id, staff_role, status,
  assigned_by_member_id, assigned_at,
  approved_by_member_id, approved_at, reason
) VALUES
  -- REQ-001 S1 (session_id=1)
  (1, 8,  'teacher', 2, 6, '2026-03-13 10:00:00', 1, '2026-03-14 09:00:00', NULL),
  (1, 16, 'ta',      2, 6, '2026-03-13 10:05:00', 1, '2026-03-14 09:05:00', NULL),

  -- REQ-001 S2 (session_id=2)
  (2, 8,  'teacher', 2, 6, '2026-03-13 10:00:00', 1, '2026-03-14 09:00:00', NULL),
  (2, 16, 'ta',      2, 6, '2026-03-13 10:05:00', 1, '2026-03-14 09:05:00', NULL),

  -- REQ-001 S3 (session_id=3)
  (3, 8,  'teacher', 2, 6, '2026-03-13 10:00:00', 1, '2026-03-14 09:00:00', NULL),
  (3, 16, 'ta',      2, 6, '2026-03-13 10:05:00', 1, '2026-03-14 09:05:00', NULL),

  -- REQ-002 S1 (session_id=4) - CANCELLED session, assignment vẫn APPROVED
  (4, 12, 'teacher', 2, 7, '2026-03-19 09:00:00', 1, '2026-03-20 09:00:00', NULL),
  (4, 21, 'ta',      2, 7, '2026-03-19 09:05:00', 1, '2026-03-20 09:05:00', NULL),

  -- REQ-002 S2 (session_id=5) - CANCELLED session
  (5, 12, 'teacher', 2, 7, '2026-03-19 09:00:00', 1, '2026-03-20 09:00:00', NULL),
  (5, 21, 'ta',      2, 7, '2026-03-19 09:05:00', 1, '2026-03-20 09:05:00', NULL),

  -- REQ-003 S6 (session_id=6) - ASSIGNED
  (6, 8,  'teacher', 2, 6, '2026-03-26 10:00:00', 1, '2026-03-27 09:00:00', NULL),
  (6, 16, 'ta',      2, 6, '2026-03-26 10:05:00', 1, '2026-03-27 09:05:00', NULL),

  -- REQ-003 S7 (session_id=7) - ASSIGNED
  (7, 9,  'teacher', 2, 6, '2026-03-26 10:00:00', 1, '2026-03-27 09:00:00', NULL),
  (7, 17, 'ta',      2, 6, '2026-03-26 10:05:00', 1, '2026-03-27 09:05:00', NULL),

  -- REQ-003 S8 (session_id=8) - ASSIGNED, 2 team
  (8, 10, 'teacher', 2, 6, '2026-03-26 10:00:00', 1, '2026-03-27 09:00:00', NULL),
  (8, 18, 'ta',      2, 6, '2026-03-26 10:05:00', 1, '2026-03-27 09:05:00', NULL),
  (8, 13, 'teacher', 2, 7, '2026-03-26 11:00:00', 1, '2026-03-27 09:10:00', NULL),
  (8, 22, 'ta',      2, 7, '2026-03-26 11:05:00', 1, '2026-03-27 09:15:00', NULL),

  -- REQ-004 S9 (session_id=9) - ASSIGNING: TL phân, manager chưa duyệt → PENDING
  (9, 14, 'teacher', 1, 7, '2026-03-29 10:00:00', NULL, NULL, NULL),
  (9, 23, 'ta',      1, 7, '2026-03-29 10:05:00', NULL, NULL, NULL),

  -- REQ-004 S10 (session_id=10) - ASSIGNMENT_REJECTED
  -- TA cũ Tran Van Son(24): REJECTED
  (10, 24, 'ta',     3, 7, '2026-03-29 10:05:00', 1, '2026-03-30 09:00:00',
   'Lần 1: TA Tran Van Son lich bi xung dot voi session REQ-003 ngay 04/04/2026. Vui long chon TA khac.'),
  -- Teacher Cao Thi Diem(15): PENDING (TL đang phân lại sau khi session bị AssignmentRejected)
  (10, 15, 'teacher', 1, 7, '2026-03-31 09:00:00', NULL, NULL, NULL),
  -- TA mới Vo Thi Tam(25): PENDING (TL đổi sau khi TA cũ bị reject)
  (10, 25, 'ta',      1, 7, '2026-03-31 09:10:00', NULL, NULL,
   'Lần 1: TA Tran Van Son lich bi xung dot voi session REQ-003 ngay 04/04/2026. Vui long chon TA khac.'),

  -- REQ-005 S11 (session_id=11) - APPROVED: hệ thống tạo assignment PENDING, TL chưa phân
  (11, NULL, 'teacher', 1, 7, NULL, NULL, NULL, NULL),
  (11, NULL, 'ta',      1, 7, NULL, NULL, NULL, NULL),

  -- REQ-005 S12 (session_id=12) - APPROVED: tương tự
  (12, NULL, 'teacher', 1, 7, NULL, NULL, NULL, NULL),
  (12, NULL, 'ta',      1, 7, NULL, NULL, NULL, NULL),

  -- REQ-006 S13 (session_id=13) - ONGOING
  (13, 8,  'teacher', 2, 6, '2026-03-26 10:00:00', 1, '2026-03-27 09:00:00', NULL),
  (13, 16, 'ta',      2, 6, '2026-03-26 10:05:00', 1, '2026-03-27 09:05:00', NULL),

  -- REQ-006 S14 (session_id=14) - ASSIGNED
  (14, 9,  'teacher', 2, 6, '2026-03-26 10:00:00', 1, '2026-03-27 09:00:00', NULL),
  (14, 19, 'ta',      2, 6, '2026-03-26 10:05:00', 1, '2026-03-27 09:05:00', NULL),

  -- REQ-009 S19 (session_id=19) - COMPLETED
  (19, 10, 'teacher', 2, 6, '2026-03-13 15:00:00', 1, '2026-03-14 09:00:00', NULL),
  (19, 18, 'ta',      2, 6, '2026-03-13 15:05:00', 1, '2026-03-14 09:05:00', NULL),

  -- REQ-009 S20 (session_id=20) - COMPLETED
  (20, 10, 'teacher', 2, 6, '2026-03-13 15:00:00', 1, '2026-03-14 09:00:00', NULL),
  (20, 18, 'ta',      2, 6, '2026-03-13 15:05:00', 1, '2026-03-14 09:05:00', NULL),

  -- REQ-009 S21 (session_id=21) - CANCELLED: assignment cũng CANCELLED
  (21, 10, 'teacher', 4, 6, '2026-03-13 15:00:00', NULL, NULL,
   'Huỷ: Session bi huy do truong to chuc su kien noi bo ngay 22/03/2026.'),
  (21, 18, 'ta',      4, 6, '2026-03-13 15:05:00', NULL, NULL,
   'Huỷ: Session bi huy do truong to chuc su kien noi bo ngay 22/03/2026.');

-- =========================================================
-- V) ATTENDANCE
-- Tạo khi manager APPROVE assignment
-- checkin/checkout: chỉ khi session ONGOING hoặc COMPLETED
-- =========================================================
INSERT INTO attendance (member_id, session_id, checkin_at, checkout_at, attendance_by_member_id, note) VALUES
  -- REQ-001 S1 COMPLETED
  (8,  1, '2026-03-18 07:55:00','2026-03-18 10:05:00', 6, 'Dung gio'),
  (16, 1, '2026-03-18 07:58:00','2026-03-18 10:02:00', 6, 'Dung gio'),
  -- REQ-001 S2 COMPLETED
  (8,  2, '2026-03-20 08:00:00','2026-03-20 10:00:00', 6, NULL),
  (16, 2, '2026-03-20 08:10:00','2026-03-20 10:00:00', 6, 'Tre 10 phut'),
  -- REQ-001 S3 COMPLETED
  (8,  3, '2026-03-22 07:57:00','2026-03-22 10:03:00', 6, NULL),
  (16, 3, '2026-03-22 08:00:00','2026-03-22 10:00:00', 6, NULL),

  -- REQ-002 CANCELLED: attendance tạo, không có checkin (cancel trước khi bắt đầu)
  (12, 4, NULL, NULL, 7, 'Session bi huy truoc khi dien ra'),
  (21, 4, NULL, NULL, 7, 'Session bi huy truoc khi dien ra'),
  (12, 5, NULL, NULL, 7, 'Session bi huy truoc khi dien ra'),
  (21, 5, NULL, NULL, 7, 'Session bi huy truoc khi dien ra'),

  -- REQ-003 S6,S7,S8: ASSIGNED (chưa diễn ra, checkin null)
  (8,  6, NULL, NULL, 6, NULL),
  (16, 6, NULL, NULL, 6, NULL),
  (9,  7, NULL, NULL, 6, NULL),
  (17, 7, NULL, NULL, 6, NULL),
  (10, 8, NULL, NULL, 6, NULL),
  (18, 8, NULL, NULL, 6, NULL),
  (13, 8, NULL, NULL, 7, NULL),
  (22, 8, NULL, NULL, 7, NULL),

  -- REQ-006 S13: ONGOING - đã checkin, chưa checkout (buổi đang diễn ra)
  (8,  13, '2026-04-01 07:58:00', NULL, 6, 'Dung gio'),
  (16, 13, '2026-04-01 08:00:00', NULL, 6, NULL),

  -- REQ-006 S14: ASSIGNED (chưa diễn ra)
  (9,  14, NULL, NULL, 6, NULL),
  (19, 14, NULL, NULL, 6, NULL),

  -- REQ-009 S19 COMPLETED
  (10, 19, '2026-03-18 13:28:00','2026-03-18 15:33:00', 6, NULL),
  (18, 19, '2026-03-18 13:30:00','2026-03-18 15:30:00', 6, NULL),
  -- REQ-009 S20 COMPLETED
  (10, 20, '2026-03-20 13:29:00','2026-03-20 15:32:00', 6, NULL),
  (18, 20, '2026-03-20 13:30:00','2026-03-20 15:30:00', 6, NULL);
  -- REQ-009 S21 CANCELLED: không tạo attendance (session bị cancel trước khi approved)

-- =========================================================
-- W) BORROWINGS & EQUIPMENT_BORROWINGS
-- =========================================================
-- BOR-001: RETURNED - Tello#3 (eq=3) đã trả đầy đủ
-- BOR-002: BORROWED  - Dobot#3 (eq=10) đang mượn chưa hạn
-- BOR-003: OVERDUE   - RPi#2 (eq=14) quá hạn + báo LOST
-- BOR-004: RETURNED  - uArm#2 (eq=12) đã trả nhưng bị DAMAGED
INSERT INTO borrowings (
  status, description, note,
  borrowed_by_member_id, lent_by_member_id,
  returned_due_date, created_at
) VALUES
  (3,'Muon Tello EDU #3 cho thuc hanh khoa Drone CB REQ-001',
   'Da tra dung han, tinh trang tot',
   8, 2, '2026-03-21 17:00:00','2026-03-18 07:00:00'),

  (1,'Muon Dobot Magician #3 cho su kien Robot Arm Challenge',
   'GV Trinh Van Nam muon cho demo, han tra 02/04',
   12, 2, '2026-04-05 17:00:00','2026-03-27 09:00:00'),

  (4,'Muon Raspberry Pi #2 cho du an Computer Vision drone REQ-009',
   'Qua han 12 ngay. Nguoi muon bao mat thiet bi ngay 29/03.',
   10, 3, '2026-03-20 17:00:00','2026-03-18 13:00:00'),

  (3,'Muon uArm Swift Pro #2 cho bu khoa ArmBot CB',
   'Da tra nhung thiet bi bi hu trong qua trinh su dung.',
   12, 2, '2026-03-30 17:00:00','2026-03-25 09:00:00');

INSERT INTO equipment_borrowings (
  borrowing_id, equipment_id, status,
  checkout_at, checkin_at, received_by_member_id
) VALUES
  -- BOR-001: Tello#3 RETURNED
  (1, 3,  2, '2026-03-18 07:00:00','2026-03-21 16:30:00', 2),
  -- BOR-002: Dobot#3 BORROWED
  (2, 10, 1, '2026-03-27 09:00:00', NULL, NULL),
  -- BOR-003: RPi#2 LOST
  (3, 14, 4, '2026-03-18 13:00:00', NULL, NULL),
  -- BOR-004: uArm#2 DAMAGED (trả về nhưng bị hỏng)
  (4, 12, 3, '2026-03-25 09:00:00','2026-03-29 10:00:00', 2);

-- =========================================================
-- X) WALLETS
-- =========================================================
INSERT INTO wallets (member_id, wallet_name, balance, description, created_at) VALUES
  (1,'Quy Chung He Thong',   0,'Quy chinh cua to chuc, ghi nhan toan bo thu chi',  '2026-01-01 08:00:00'),
  (1,'Quy Dong Gop Member',  0,'Nhan cac khoan dong gop tu thanh vien',             '2026-01-01 08:00:00'),
  (6,'Quy Team Drone & UAV', 0,'Quan ly chi phi hoat dong Team Drone & UAV',        '2026-01-01 09:00:00'),
  (7,'Quy Team Arm Bot',     0,'Quan ly chi phi hoat dong Team Arm Bot',             '2026-01-01 09:00:00');
-- wallet_id: 1=Quy Chung, 2=Quy Dong Gop, 3=Quy Drone, 4=Quy ArmBot

-- =========================================================
-- Y) TASK_REPORTS (chỉ cho sessions đã COMPLETED và member đã checkin+checkout)
-- REQ-001 (s1,s2,s3 COMPLETED): Teacher=8, TA=16
-- REQ-009 (s19,s20 COMPLETED): Teacher=10, TA=18
-- =========================================================
INSERT INTO task_reports (member_id, request_id, session_id, title, description, start_at, end_at, created_at) VALUES
  -- REQ-001 S1: Teacher(8) + TA(16)
  (8,  1, 1, 'Bao cao Drone CB S1 - Le Quy Don',
   'Hoc sinh hung thu, nam duoc ly thuyet bay va quy dinh UAV',
   '2026-03-18 08:00:00','2026-03-18 10:00:00','2026-03-18 11:00:00'),

  (16, 1, 1, 'Bao cao TA - Drone CB S1 - Le Quy Don',
   'Ho tro hoc sinh thao lap drone, giai thich cac linh kien',
   '2026-03-18 08:00:00','2026-03-18 10:00:00','2026-03-18 11:30:00'),

  -- REQ-001 S2: Teacher(8)
  (8,  1, 2, 'Bao cao Drone CB S2 - Le Quy Don',
   'Hoc sinh thao lap thanh thao, 1 ban lam gay canh quat - da xu ly',
   '2026-03-20 08:00:00','2026-03-20 10:00:00','2026-03-20 11:00:00'),

  -- REQ-001 S3: Teacher(8)
  (8,  1, 3, 'Bao cao Drone CB S3 - Le Quy Don',
   'Tat ca hoc sinh thuc hien takeoff/landing thanh cong',
   '2026-03-22 08:00:00','2026-03-22 10:00:00','2026-03-22 11:00:00'),

  -- REQ-009 S19: Teacher(10)
  (10, 9, 19,'Bao cao Drone SDK S1 - Phan Dang Luu',
   'Hoc sinh ket noi Tello SDK thanh cong, thuc hien lenh co ban',
   '2026-03-18 13:30:00','2026-03-18 15:30:00','2026-03-18 16:00:00'),

  -- REQ-009 S20: Teacher(10)
  (10, 9, 20,'Bao cao Drone SDK S2 - Phan Dang Luu',
   'Hoc sinh lap trinh bay hinh vuong/tam giac thanh cong',
   '2026-03-20 13:30:00','2026-03-20 15:30:00','2026-03-20 16:00:00');

-- task_report_id: 1,2,3,4,5,6

-- =========================================================
-- Z) TRANSACTIONS & EXPENSES & CONTRIBUTIONS
-- =========================================================
INSERT INTO transactions (wallet_id, amount, transactiontype, description, transaction_date, created_by) VALUES
  -- EXPENSE (type=1)
  (3, 150000, 1,'Van chuyen thiet bi drone den THPT Le Quy Don - S1', '2026-03-19 09:00:00', 8),   -- tx=1
  (3,  80000, 1,'Mua nuoc uong cho team buoi day S1 tai Le Quy Don',   '2026-03-19 09:05:00', 8),   -- tx=2
  (3, 120000, 1,'In tai lieu handout cho hoc sinh buoi Drone CB S1',   '2026-03-19 09:10:00', 16),  -- tx=3
  (3, 150000, 1,'Van chuyen thiet bi drone den THPT Le Quy Don - S3', '2026-03-23 09:00:00', 8),   -- tx=4
  (3, 800000, 1,'Mua canh quat thay the cho DJI Tello bi hong sau S2','2026-03-21 14:00:00', 6),   -- tx=5
  (3, 200000, 1,'Van chuyen thiet bi drone den THPT Phan Dang Luu S1','2026-03-19 10:00:00', 10),  -- tx=6
  (3, 100000, 1,'Mua nuoc uong cho team buoi day S1 Phan Dang Luu',   '2026-03-19 10:05:00', 18),  -- tx=7
  -- CONTRIBUTION (type=2)
  (2, 200000, 2,'Dong gop quy thang 3/2026 - Vu Hoang Long',  '2026-03-09 08:00:00', 8),   -- tx=8
  (2, 200000, 2,'Dong gop quy thang 3/2026 - Dang Thi Mai',   '2026-03-09 09:00:00', 9),   -- tx=9
  (2, 200000, 2,'Dong gop quy thang 3/2026 - Trinh Van Nam',  '2026-03-09 09:30:00', 12),  -- tx=10
  (2, 200000, 2,'Dong gop quy thang 3/2026 - Hoang Thi Yen',  '2026-03-09 10:00:00', 13);  -- tx=11

INSERT INTO expenses (
  task_report_id, transaction_id, amount, description,
  approved_by_member_id, approved_at, reject_reason, status, created_at
) VALUES
  -- task_report 1 (Teacher=8, REQ001 S1): 2 APPROVED
  (1, 1, 150000,'Van chuyen thiet bi drone den THPT Le Quy Don S1',
   1,'2026-03-19 09:00:00',NULL, 2,'2026-03-18 11:00:00'),
  (1, 2,  80000,'Mua nuoc uong cho team buoi day S1',
   1,'2026-03-19 09:05:00',NULL, 2,'2026-03-18 11:05:00'),

  -- task_report 2 (TA=16, REQ001 S1): 1 APPROVED
  (2, 3, 120000,'In tai lieu handout cho hoc sinh buoi Drone CB S1',
   1,'2026-03-19 09:10:00',NULL, 2,'2026-03-18 11:30:00'),

  -- task_report 3 (Teacher=8, REQ001 S2): 1 REJECTED + 1 PENDING (nộp lại)
  (3, NULL, 90000,'Mua bang dinh de dan so do drone len bang',
   1,'2026-03-21 10:00:00',
   'Khoan chi nay can kem hoa don hop le, vui long bo sung',
   3,'2026-03-20 11:00:00'),
  (3, NULL, 90000,'Mua bang dinh de dan so do drone len bang (bo sung hoa don)',
   NULL, NULL, NULL, 1,'2026-03-22 09:00:00'),

  -- task_report 4 (Teacher=8, REQ001 S3): 1 APPROVED
  (4, 4, 150000,'Van chuyen thiet bi drone den THPT Le Quy Don S3',
   1,'2026-03-23 09:00:00',NULL, 2,'2026-03-22 11:00:00'),

  -- Không gắn task_report: TL Drone(6) mua canh quat → APPROVED
  (NULL, 5, 800000,'Mua canh quat thay the cho DJI Tello bi hong sau S2',
   1,'2026-03-21 14:00:00',NULL, 2,'2026-03-20 14:00:00'),

  -- task_report 5 (Teacher=10, REQ009 S19): 1 APPROVED
  (5, 6, 200000,'Van chuyen thiet bi drone den THPT Phan Dang Luu S1',
   1,'2026-03-19 10:00:00',NULL, 2,'2026-03-18 16:00:00'),

  -- task_report 6 (Teacher=10, REQ009 S20): 1 APPROVED + 1 PENDING
  (6, 7, 100000,'Mua nuoc uong cho team buoi day S2 Phan Dang Luu',
   1,'2026-03-21 10:00:00',NULL, 2,'2026-03-20 16:00:00'),
  (6, NULL, 250000,'Mua them day cap USB va bo sac cho thiet bi',
   NULL, NULL, NULL, 1,'2026-03-20 16:30:00'),

  -- Không gắn task_report: TA Dinh Thi Bich(17) PENDING
  (NULL, NULL, 500000,'In tai lieu 40 bo cho toan khoa Drone CB + Drone SDK',
   NULL, NULL, NULL, 1,'2026-03-23 10:00:00');

INSERT INTO contributions (member_id, transaction_id, amount, description, payment_img, created_at) VALUES
  (8,  8,  200000,'Dong gop quy thang 3/2026', NULL,'2026-03-09 08:00:00'),
  (9,  9,  200000,'Dong gop quy thang 3/2026', NULL,'2026-03-09 09:00:00'),
  (12, 10, 200000,'Dong gop quy thang 3/2026', NULL,'2026-03-09 09:30:00'),
  (13, 11, 200000,'Dong gop quy thang 3/2026', NULL,'2026-03-09 10:00:00');

-- =========================================================
-- AA) CONTRACTS
-- =========================================================
INSERT INTO contracts (created_by_member_id, session_id, amount, contract_code, is_paid, created_at, updated_at) VALUES
  -- REQ-001 COMPLETED
  (6, 1, 3000000,'CTR-2026-001-S1', true, '2026-03-13 10:00:00','2026-03-18 11:00:00'),
  (6, 2, 3000000,'CTR-2026-001-S2', true, '2026-03-13 10:00:00','2026-03-20 11:00:00'),
  (6, 3, 3000000,'CTR-2026-001-S3', true, '2026-03-13 10:00:00','2026-03-22 11:00:00'),
  -- REQ-003 PUBLISHED (chưa paid)
  (6, 6, 3500000,'CTR-2026-003-S1', false,'2026-03-25 10:00:00','2026-03-25 10:00:00'),
  (6, 7, 3500000,'CTR-2026-003-S2', false,'2026-03-25 10:00:00','2026-03-25 10:00:00'),
  (6, 8, 3500000,'CTR-2026-003-S3', false,'2026-03-25 10:00:00','2026-03-25 10:00:00'),
  -- REQ-009 COMPLETED
  (6,19, 3000000,'CTR-2026-009-S1', true, '2026-03-13 15:00:00','2026-03-18 16:00:00'),
  (6,20, 3000000,'CTR-2026-009-S2', true, '2026-03-13 15:00:00','2026-03-20 16:00:00');

-- =========================================================
-- AB) NOTIFICATIONS
-- =========================================================
INSERT INTO notifications (member_id, type, title, message, created_at, read_at) VALUES
  -- REQ-001
  (4,'REQUEST','Yeu cau REQ-001 da duoc tao',
   'REQ-2026-001 Drone Co Ban - THPT Le Quy Don da gui, dang cho phe duyet.',
   '2026-03-11 10:05:00','2026-03-11 10:10:00'),
  (6,'REQUEST','REQ-001 duoc phe duyet - can phan cong',
   'REQ-2026-001 Drone CB da duoc phe duyet. Vui long phan cong GV va TA cho 3 buoi.',
   '2026-03-13 09:05:00','2026-03-13 09:30:00'),
  (8,'ASSIGNMENT','Ban duoc phan cong day buoi hoc',
   'TL Le Anh Khoa phan cong ban day 3 buoi Drone CB tai THPT Le Quy Don (10-19/03/2026).',
   '2026-03-13 10:05:00','2026-03-13 10:30:00'),
  (8,'ASSIGNMENT','Phan cong duoc Manager phe duyet',
   'Manager da phe duyet phan cong day 3 buoi Drone CB - THPT Le Quy Don.',
   '2026-03-14 09:05:00','2026-03-14 09:30:00'),

  -- REQ-002 CANCELLED
  (5,'REQUEST','REQ-002 bi Manager huy',
   'Manager da huy REQ-2026-002 ArmBot CB - THPT Tran Dai Nghia. Ly do: truong doi lich sang thang 4.',
   '2026-03-27 15:05:00','2026-03-27 15:30:00'),
  (12,'SESSION','Cac session bi huy - REQ-002',
   'Cac buoi hoc ArmBot CB tai THPT Tran Dai Nghia (17 & 25/03) bi huy do Request bi Manager huy.',
   '2026-03-27 15:05:00','2026-03-27 16:00:00'),

  -- REQ-003 PUBLISHED
  (4,'REQUEST','REQ-003 da duoc phe duyet',
   'REQ-2026-003 Drone Lap Trinh - THPT NTMK da duoc phe duyet. Dang trong qua trinh phan cong.',
   '2026-03-25 09:05:00','2026-03-25 09:30:00'),
  (6,'REQUEST','REQ-003 - tat ca assignment da duoc duyet, chuyen sang Published',
   'REQ-2026-003 tat ca session da co trang thai Assigned. Request da chuyen sang Published.',
   '2026-03-30 10:05:00','2026-03-30 10:30:00'),

  -- REQ-004 ASSIGNING - assignment rejected
  (7,'ASSIGNMENT','Assignment REQ-004 S10 bi Manager tu choi',
   'Manager tu choi assignment TA Tran Van Son buoi 2 REQ-004. Ly do: lich xung dot. Vui long phan cong lai.',
   '2026-03-30 09:05:00','2026-03-30 09:30:00'),

  -- REQ-005 APPROVED
  (5,'REQUEST','REQ-005 da duoc phe duyet, cho phan cong',
   'REQ-2026-005 ArmBot CB - THCS Nguyen Du da duoc Manager phe duyet. Can phan cong GV va TA.',
   '2026-03-30 09:05:00','2026-03-30 09:30:00'),
  (7,'REQUEST','REQ-005 can phan cong GV va TA',
   'REQ-2026-005 co 2 session can duoc phan cong. Vui long phan cong thanh vien team.',
   '2026-03-30 09:10:00',NULL),

  -- REQ-006 ONGOING
  (8,'SESSION','Buoi hoc dang dien ra - REQ-006 S1',
   'Buoi 1 Drone CB tai THPT Binh Thanh dang dien ra (29/03/2026 08:00-10:00). Nho diem danh dung gio.',
   '2026-04-01 07:55:00','2026-04-01 07:58:00'),

  -- REQ-007 PENDING (rejected 2 lần)
  (4,'REQUEST','REQ-007 bi Manager tu choi lan 1',
   'Manager tu choi REQ-2026-007 STEM Summer Camp lan 1. Ly do: trung lich noi bo ngay 05/04.',
   '2026-03-18 10:00:00','2026-03-18 10:30:00'),
  (4,'REQUEST','REQ-007 bi Manager tu choi lan 2',
   'Manager tu choi REQ-2026-007 lan 2. Ly do: so luong TA (5) vuot kha nang cung ung, giam con 3.',
   '2026-03-25 14:00:00','2026-03-25 14:30:00'),
  (1,'REQUEST','REQ-007 da duoc chinh sua, cho duyet lai',
   'PC Nguyen Thi Hoa da chinh sua REQ-2026-007 STEM Summer Camp va nop lai. Vui long xem xet.',
   '2026-04-01 09:05:00',NULL),

  -- REQ-009 COMPLETED (session 3 cancelled)
  (10,'SESSION','Session 3 REQ-009 bi huy',
   'Session 3 Drone SDK tai THPT Phan Dang Luu (22/03) bi huy do truong co su kien noi bo.',
   '2026-03-24 10:05:00','2026-03-24 10:30:00'),
  (4,'REQUEST','REQ-009 da hoan thanh',
   'REQ-2026-009 Drone SDK - THPT Phan Dang Luu da hoan thanh (2/3 session completed, 1 cancelled).',
   '2026-03-20 16:00:00','2026-03-21 09:00:00'),

  -- Borrowings
  (8,'BORROWING','Phieu muon thiet bi tao thanh cong',
   'Phieu muon: DJI Tello EDU #3 (EQ-TELLO-003). Nguoi cho muon: Tran Quoc Bao. Han tra: 18/03/2026.',
   '2026-03-18 07:05:00','2026-03-18 07:30:00'),
  (10,'BORROWING','Nhac nho: RPi #2 qua han tra va bi bao mat',
   'Raspberry Pi 4B #2 (EQ-RPI-002) da qua han tra 12 ngay va duoc bao la mat. Vui long lien he ngay.',
   '2026-04-01 08:00:00',NULL),
  (12,'BORROWING','uArm Swift Pro #2 bi bao hong sau khi tra',
   'uArm Swift Pro #2 (EQ-UARM-002) da duoc ghi nhan la bi hu sau khi GV Trinh Van Nam tra lai.',
   '2026-03-29 10:05:00','2026-03-29 11:00:00'),

  -- Expenses
  (8,'TRANSACTION','Cac khoan chi S1 REQ-001 duoc Manager duyet',
   'Manager phe duyet 2 khoan chi Drone CB S1: van chuyen 150k, nuoc 80k.',
   '2026-03-19 09:15:00','2026-03-19 09:45:00'),
  (8,'TRANSACTION','Khoan chi mua bang dinh bi tu choi',
   'Manager tu choi Expense 90k - Mua bang dinh. Ly do: can kem hoa don hop le.',
   '2026-03-21 10:05:00','2026-03-21 10:30:00'),
  (8,'TRANSACTION','Contribution quy thang 3/2026',
   'Ban da dong gop 200.000 VND vao Quy Dong Gop Member thang 3/2026.',
   '2026-03-09 08:05:00','2026-03-09 08:30:00');

-- =========================================================
-- AC) AUDIT LOGS
-- entity_type: 1=ASSIGNMENT, 2=ATTENDANCE, 3=AUTH_SESSION,
--   4=BORROWING, 5=CATEGORY, 6=COURSE, 7=EQUIPMENT,
--   8=RESERVATION, 9=EVENT, 10=USER, 11=MEMBER,
--   12=REQUEST, 13=SESSION, 14=SKILL, 15=SUBJECT_SESSION,
--   16=SUBJECT, 17=TASK_REPORT, 18=TEAM, 19=TOPIC, 20=TRANSACTION
-- =========================================================
INSERT INTO audit_logs (user_id, action, entity_type, entity_id, description, created_at) VALUES

  -- ===== entity_type=1: ASSIGNMENT =====
  (6,'ASSIGN_MEMBER',1,1,
   'Team Leader Le Anh Khoa đã phân công Vu Hoang Long (MemberId: 8) dạy buổi 1 - REQ-2026-001',
   '2026-03-13 10:00:00'),
  (6,'ASSIGN_MEMBER',1,2,
   'Team Leader Le Anh Khoa đã phân công Phan Van An (MemberId: 16) dạy buổi 1 - REQ-2026-001',
   '2026-03-13 10:05:00'),
  (6,'ASSIGN_MEMBER',1,11,
   'Team Leader Le Anh Khoa đã phân công Vu Hoang Long (MemberId: 8) dạy buổi 1 - REQ-2026-003',
   '2026-03-26 10:00:00'),
  (7,'ASSIGN_MEMBER',1,15,
   'Team Leader Pham Thi Ngoc đã phân công Hoang Thi Yen (MemberId: 13) dạy buổi 3 - REQ-2026-003',
   '2026-03-26 11:00:00'),
  (7,'ASSIGN_MEMBER',1,19,
   'Team Leader Pham Thi Ngoc đã phân công Ly Minh Tuan (MemberId: 14) dạy buổi 1 - REQ-2026-004',
   '2026-03-29 10:00:00'),
  (7,'ASSIGN_MEMBER',1,21,
   'Team Leader Pham Thi Ngoc đã phân công Tran Van Son (MemberId: 24) dạy buổi 2 - REQ-2026-004',
   '2026-03-29 10:05:00'),
  (7,'ASSIGN_MEMBER',1,23,
   'Team Leader Pham Thi Ngoc đã phân công Cao Thi Diem (MemberId: 15) dạy buổi 2 - REQ-2026-004 (sau reject)',
   '2026-03-31 09:00:00'),
  (7,'ASSIGN_MEMBER',1,24,
   'Team Leader Pham Thi Ngoc đã phân công Vo Thi Tam (MemberId: 25) dạy buổi 2 - REQ-2026-004 (sau reject)',
   '2026-03-31 09:10:00'),
  (6,'ASSIGN_MEMBER',1,31,
   'Team Leader Le Anh Khoa đã phân công Vu Hoang Long (MemberId: 8) dạy buổi 1 - REQ-2026-006',
   '2026-03-26 10:00:00'),
  (1,'APPROVE_ASSIGNMENT',1,1,
   'Manager Nguyen Van Minh đã phê duyệt phân công Vu Hoang Long (MemberId: 8) dạy buổi 1 - REQ-2026-001',
   '2026-03-14 09:00:00'),
  (1,'APPROVE_ASSIGNMENT',1,11,
   'Manager Nguyen Van Minh đã phê duyệt phân công Vu Hoang Long (MemberId: 8) dạy buổi 1 - REQ-2026-003',
   '2026-03-27 09:00:00'),
  (1,'APPROVE_ASSIGNMENT',1,15,
   'Manager Nguyen Van Minh đã phê duyệt phân công Hoang Thi Yen (MemberId: 13) dạy buổi 3 - REQ-2026-003',
   '2026-03-27 09:10:00'),
  (1,'REJECT_ASSIGNMENT',1,21,
   'Manager Nguyen Van Minh đã từ chối phân công lần 1 cho Tran Van Son (MemberId: 24) dạy buổi 2 - REQ-2026-004. Lý do: Lịch bị xung đột.',
   '2026-03-30 09:00:00'),

  -- ===== entity_type=2: ATTENDANCE =====
  (6,'CHECK_IN',2,1,
   'Le Anh Khoa đã check-in 2 thành viên (MemberId: 8, 16) tại buổi 1 - REQ-2026-001',
   '2026-03-18 07:58:00'),
  (6,'CHECK_OUT',2,1,
   'Le Anh Khoa đã check-out 2 thành viên (MemberId: 8, 16) tại buổi 1 - REQ-2026-001',
   '2026-03-18 10:05:00'),
  (6,'CHECK_IN',2,2,
   'Le Anh Khoa đã check-in 2 thành viên (MemberId: 8, 16) tại buổi 2 - REQ-2026-001',
   '2026-03-20 08:02:00'),
  (6,'CHECK_OUT',2,2,
   'Le Anh Khoa đã check-out 2 thành viên (MemberId: 8, 16) tại buổi 2 - REQ-2026-001',
   '2026-03-20 10:01:00'),
  (6,'CHECK_IN',2,3,
   'Le Anh Khoa đã check-in 2 thành viên (MemberId: 8, 16) tại buổi 3 - REQ-2026-001',
   '2026-03-22 07:59:00'),
  (6,'CHECK_OUT',2,3,
   'Le Anh Khoa đã check-out 2 thành viên (MemberId: 8, 16) tại buổi 3 - REQ-2026-001',
   '2026-03-22 10:03:00'),
  (6,'CHECK_IN',2,13,
   'Le Anh Khoa đã check-in 2 thành viên (MemberId: 8, 16) tại buổi 1 - REQ-2026-006',
   '2026-04-01 07:59:00'),
  (8,'DELEGATE_ATTENDANCE',2,3,
   'Vu Hoang Long đã uỷ quyền điểm danh cho Phan Van An (MemberId: 16) tại buổi 3 - REQ-2026-001',
   '2026-03-22 07:50:00'),

  -- ===== entity_type=3: AUTH SESSION =====
  (1,'LOGIN',3,1,
   'Người dùng manager@fpt.edu.vn đã đăng nhập từ thiết bị MacBook Pro (macOS)',
   '2026-04-01 08:00:00'),
  (6,'LOGIN',3,2,
   'Người dùng tl.drone@fpt.edu.vn đã đăng nhập từ thiết bị iPhone 15 (iOS)',
   '2026-04-01 07:50:00'),
  (4,'LOGOUT',3,3,
   'Người dùng pc1@fpt.edu.vn đã đăng xuất khỏi thiết bị Chrome Windows (web)',
   '2026-03-31 18:00:00'),

  -- ===== entity_type=4: BORROWING =====
  (2,'CREATE_BORROWING',4,1,
   'Vu Hoang Long đã mượn 1 thiết bị từ Tran Quoc Bao (MemberId: 2) từ 15/03/2026 đến 18/03/2026. Thiết bị: EQ-TELLO-003. Session: REQ-2026-001',
   '2026-03-18 07:00:00'),
  (2,'CREATE_BORROWING',4,2,
   'Trinh Van Nam đã mượn 1 thiết bị từ Tran Quoc Bao (MemberId: 2) từ 29/03/2026 đến 07/04/2026. Thiết bị: EQ-DOBOT-003. Session: REQ-2026-002',
   '2026-03-27 09:00:00'),
  (3,'CREATE_BORROWING',4,3,
   'Bui Van Hung đã mượn 1 thiết bị từ Nguyen Lan Anh (MemberId: 3) từ 15/03/2026 đến 17/03/2026. Thiết bị: EQ-RPI-002. Session: REQ-2026-009',
   '2026-03-18 13:00:00'),
  (2,'CREATE_BORROWING',4,4,
   'Trinh Van Nam đã mượn 1 thiết bị từ Tran Quoc Bao (MemberId: 2) từ 27/03/2026 đến 01/04/2026. Thiết bị: EQ-UARM-002. Session: REQ-2026-002',
   '2026-03-25 09:00:00'),
  (2,'ADD_EQUIPMENT_TO_BORROWING',4,1,
   'Tran Quoc Bao đã thêm thiết bị vào phiếu mượn (BorrowingId: 1). Thiết bị: EQ-TELLO-003 (Id: 3).',
   '2026-03-18 07:02:00'),
  (2,'UPDATE_EQUIPMENT_BORROWING',4,1,
   'Tran Quoc Bao đã cập nhật trạng thái thiết bị trong phiếu mượn (BorrowingId: 1). Chi tiết: {EBId: 1 → Returned}.',
   '2026-03-21 16:30:00'),
  (3,'UPDATE_EQUIPMENT_BORROWING',4,3,
   'Nguyen Lan Anh đã cập nhật trạng thái thiết bị trong phiếu mượn (BorrowingId: 3). Chi tiết: {EBId: 3 → Lost}.',
   '2026-04-01 08:05:00'),
  (2,'UPDATE_EQUIPMENT_BORROWING',4,4,
   'Tran Quoc Bao đã cập nhật trạng thái thiết bị trong phiếu mượn (BorrowingId: 4). Chi tiết: {EBId: 4 → Damaged}.',
   '2026-03-29 10:00:00'),

  -- ===== entity_type=5: CATEGORY =====
  (1,'CREATE_CATEGORY',5,1,'Nguyen Van Minh đã tạo category "Drone & UAV" (ID: 1).','2026-01-10 09:00:00'),
  (1,'UPDATE_CATEGORY',5,3,
   'Nguyen Van Minh đã cập nhật category "Thiet bi Dien tu" (ID: 3). Thay đổi: {Mô tả: "cũ" → "Arduino, Raspberry Pi, cam bien va linh kien dien tu"}.',
   '2026-01-15 10:00:00'),
  (1,'DELETE_CATEGORY',5,99,'Nguyen Van Minh đã xóa category "Test Category" (ID: 99).','2026-01-12 11:00:00'),

  -- ===== entity_type=6: COURSE =====
  (1,'CREATE_COURSE',6,1,
   'Nguyen Van Minh đã tạo khóa học "Drone Co Ban" (Code: CRS-DRONE-BAS). SubjectIds: 1, 2.',
   '2026-01-10 09:30:00'),
  (1,'UPDATE_COURSE',6,2,
   'Nguyen Van Minh đã cập nhật thông tin khóa học "Drone Lap Trinh Nang Cao" (Code: CRS-DRONE-ADV). Thay đổi: {Description: "cũ" → "Lap trinh drone tu dong: Tello SDK, ArduPilot, Mission Planner."}.',
   '2026-01-20 14:00:00'),
  (1,'DEACTIVATE_COURSE',6,5,
   'Nguyen Van Minh đã đổi trạng thái hoạt động khóa học "STEM Summer Camp" (Code: CRS-STEM-CAMP). Trạng thái: Hoạt động → Không hoạt động.',
   '2026-02-01 10:00:00'),
  (1,'ACTIVATE_COURSE',6,5,
   'Nguyen Van Minh đã đổi trạng thái hoạt động khóa học "STEM Summer Camp" (Code: CRS-STEM-CAMP). Trạng thái: Không hoạt động → Hoạt động.',
   '2026-02-05 09:00:00'),
  (1,'DELETE_COURSE',6,99,'Nguyen Van Minh đã xóa khóa học "Test Course" (CourseId: 99).','2026-01-08 15:00:00'),

  -- ===== entity_type=7: EQUIPMENT =====
  (2,'CREATE_EQUIPMENT',7,1,
   'Tran Quoc Bao đã tạo thiết bị "DJI Tello EDU #1" (Code: EQ-TELLO-001). CategoryId: 1.',
   '2026-01-10 10:00:00'),
  (2,'CREATE_EQUIPMENT',7,8,
   'Tran Quoc Bao đã tạo thiết bị "Dobot Magician #1" (Code: EQ-DOBOT-001). CategoryId: 2.',
   '2026-01-10 10:15:00'),
  (2,'UPDATE_EQUIPMENT',7,3,
   'Tran Quoc Bao đã cập nhật thông tin thiết bị "DJI Tello EDU #3" (ID: 3). Thay đổi: {Mô tả: cũ → mới}.',
   '2026-01-15 11:00:00'),
  (2,'UPDATE_EQUIPMENT_STATUS',7,6,
   'Tran Quoc Bao đã cập nhật trạng thái thiết bị "Drone dua Eachine E010 #2" (ID: 6). Trạng thái: Available → Unavailable. (Hệ thống đã tạm huỷ 0 lịch đặt trong tương lai).',
   '2026-02-10 09:00:00'),
  (3,'UPDATE_EQUIPMENT_STATUS',7,14,
   'Nguyen Lan Anh đã cập nhật trạng thái thiết bị "Raspberry Pi 4B 8GB #2" (ID: 14). Trạng thái: Borrowed → Lost. (Hệ thống đã tạm huỷ 0 lịch đặt trong tương lai).',
   '2026-04-01 08:10:00'),
  (2,'UPDATE_EQUIPMENT_STATUS',7,12,
   'Tran Quoc Bao đã cập nhật trạng thái thiết bị "uArm Swift Pro #2" (ID: 12). Trạng thái: Borrowed → Damaged. (Hệ thống đã tạm huỷ 0 lịch đặt trong tương lai).',
   '2026-03-29 10:05:00'),

  -- ===== entity_type=8: RESERVATION =====
  (1,'CREATE_RESERVATION',8,1,
   'Nguyen Van Minh đã tạo lịch đặt thiết bị (ReservationId: 1) từ 15/03 07:30 đến 10:30. Thiết bị: EQ-TELLO-001, EQ-TELLO-002. Session: Buổi 1 - REQ-2026-001.',
   '2026-03-13 09:30:00'),
  (1,'CREATE_RESERVATION',8,4,
   'Nguyen Van Minh đã tạo lịch đặt thiết bị (ReservationId: 4) từ 31/03 13:00 đến 16:00. Thiết bị: EQ-TELLO-001, EQ-TELLO-002. Session: Buổi 1 - REQ-2026-003.',
   '2026-03-25 09:30:00'),
  (1,'CREATE_RESERVATION',8,7,
   'Nguyen Van Minh đã tạo lịch đặt thiết bị (ReservationId: 7) từ 29/03 07:30 đến 10:30. Thiết bị: EQ-TELLO-003, EQ-TELLO-004. Session: Buổi 1 - REQ-2026-006.',
   '2026-03-26 09:30:00'),
  (1,'UPDATE_RESERVATION',8,1,
   'Nguyen Van Minh đã cập nhật lịch đặt (ReservationId: 1). Thay đổi: Thời gian: 07:00-10:00 → 07:30-10:30.',
   '2026-03-13 09:35:00'),

  -- ===== entity_type=9: EVENT =====
  (1,'CREATE_EVENT',9,1,
   'Nguyen Van Minh đã tạo sự kiện "Drone Racing & Show 2026" (EventId: 1, Code: EVT-DRONECON-2026). Số buổi: 3. Chi tiết: Khai mac, Vong loai, Chung ket.',
   '2026-01-05 09:00:00'),
  (1,'UPDATE_EVENT',9,2,
   'Nguyen Van Minh đã cập nhật sự kiện "Robot Arm Challenge 2026" (EventId: 2, Code: EVT-ARMBOT-2026). Thay đổi: Description: "cũ" → mới.',
   '2026-01-10 10:00:00'),
  (1,'ACTIVATE_EVENT',9,3,
   'Nguyen Van Minh đã kích hoạt sự kiện "STEM Festival 2026" (EventId: 3, Code: EVT-STEMFEST-2026). Trạng thái: Không hoạt động → Hoạt động.',
   '2026-01-08 11:00:00'),
  (1,'DEACTIVATE_EVENT',9,3,
   'Nguyen Van Minh đã vô hiệu hóa sự kiện "STEM Festival 2026" (EventId: 3, Code: EVT-STEMFEST-2026). Trạng thái: Hoạt động → Không hoạt động.',
   '2026-01-07 15:00:00'),
  (1,'DELETE_EVENT',9,99,'Nguyen Van Minh đã xóa sự kiện "Test Event" (EventId: 99).','2026-01-06 16:00:00'),

  -- ===== entity_type=10: USER =====
  (1,'CREATE_USER',10,6,
   'Nguyen Van Minh đã tạo user ''tl.drone@fpt.edu.vn'' với roleId 2. MemberInfo: Le Anh Khoa - Team Drone & UAV.',
   '2026-01-15 09:00:00'),
  (1,'CREATE_USER',10,2,
   'Nguyen Van Minh đã tạo user ''equipmgr1@fpt.edu.vn'' với roleId 6. MemberInfo: Tran Quoc Bao.',
   '2026-01-15 09:10:00'),
  (5,'FORGOT_PASSWORD',10,5,
   'Yêu cầu OTP reset mật khẩu cho email ''pc2@fpt.edu.vn''.',
   '2026-03-28 08:00:00'),
  (5,'RESET_PASSWORD',10,5,
   'User ''pc2@fpt.edu.vn'' đã reset mật khẩu thành công.',
   '2026-03-28 08:05:00'),
  (8,'CHANGE_PASSWORD',10,8,
   'User ''teacher.drone1@fpt.edu.vn'' đã tự đổi mật khẩu.',
   '2026-03-09 14:00:00'),
  (1,'ACTIVATE_USER',10,16,
   'Nguyen Van Minh đã kích hoạt tài khoản ''ta.drone1@fpt.edu.vn''.',
   '2026-01-16 09:30:00'),
  (1,'DEACTIVATE_USER',10,20,
   'Nguyen Van Minh đã vô hiệu hóa tài khoản ''ta.drone5@fpt.edu.vn''.',
   '2026-03-09 11:00:00'),
  (1,'ASSIGN_ROLE',10,20,
   'Quản lý ''manager@fpt.edu.vn'' đã gán vai trò cho User ''ta.drone5@fpt.edu.vn'' từ ''ta'' → ''teacher''.',
   '2026-01-20 10:00:00'),

  -- ===== entity_type=11: MEMBER =====
  (8,'UPDATE_MEMBER',11,8,
   'teacher.drone1@fpt.edu.vn đã cập nhật thông tin cá nhân. Thay đổi: {Số điện thoại: "0901111005" → "0909111005"}.',
   '2026-03-09 14:05:00'),
  (7,'UPDATE_MEMBER',11,7,
   'tl.armbot@fpt.edu.vn đã cập nhật thông tin cá nhân. Thay đổi: {Mã ngân hàng: "TCB" → "VCB"; Tên ngân hàng: "Techcombank" → "Vietcombank"}.',
   '2026-03-13 09:00:00'),

  -- ===== entity_type=12: REQUEST =====
  (4,'CREATE_REQUEST',12,1,
   'PC Nguyen Thi Hoa đã tạo yêu cầu REQ-2026-001 "Drone Co Ban - THPT Le Quy Don" cho khóa CRS-DRONE-BAS. Số buổi: 3.',
   '2026-03-11 10:00:00'),
  (5,'CREATE_REQUEST',12,2,
   'PC Tran Minh Duc đã tạo yêu cầu REQ-2026-002 "ArmBot Co Ban - THPT Tran Dai Nghia" cho khóa CRS-ARM-BAS. Số buổi: 2.',
   '2026-03-16 09:00:00'),
  (4,'CREATE_REQUEST',12,3,
   'PC Nguyen Thi Hoa đã tạo yêu cầu REQ-2026-003 "Drone Lap Trinh - THPT NTMK" cho khóa CRS-DRONE-ADV. Số buổi: 3.',
   '2026-03-22 14:00:00'),
  (5,'CREATE_REQUEST',12,4,
   'PC Tran Minh Duc đã tạo yêu cầu REQ-2026-004 "ArmBot Nang Cao - THPT Gia Dinh" cho khóa CRS-ARM-ADV. Số buổi: 2.',
   '2026-03-25 10:00:00'),
  (4,'CREATE_REQUEST',12,5,
   'PC Nguyen Thi Hoa đã tạo yêu cầu REQ-2026-005 "ArmBot Co Ban - THCS Nguyen Du" cho khóa CRS-ARM-BAS. Số buổi: 2.',
   '2026-03-28 11:00:00'),
  (5,'CREATE_REQUEST',12,6,
   'PC Tran Minh Duc đã tạo yêu cầu REQ-2026-006 "Drone Co Ban - THPT Binh Thanh" cho khóa CRS-DRONE-BAS. Số buổi: 2.',
   '2026-03-24 14:00:00'),
  (4,'CREATE_REQUEST',12,7,
   'PC Nguyen Thi Hoa đã tạo yêu cầu REQ-2026-007 "STEM Summer Camp 2026" cho khóa CRS-STEM-CAMP. Số buổi: 3.',
   '2026-03-13 09:00:00'),
  (5,'CREATE_REQUEST',12,8,
   'PC Tran Minh Duc đã tạo yêu cầu REQ-2026-008 "Drone Racing & Show 2026" cho sự kiện EVT-DRONECON-2026. Số buổi: 1.',
   '2026-04-01 08:30:00'),
  (4,'CREATE_REQUEST',12,9,
   'PC Nguyen Thi Hoa đã tạo yêu cầu REQ-2026-009 "Drone SDK - THPT Phan Dang Luu" cho khóa CRS-DRONE-ADV. Số buổi: 3.',
   '2026-03-11 14:00:00'),
  (4,'UPDATE_REQUEST',12,7,
   'PC Nguyen Thi Hoa đã cập nhật yêu cầu REQ-2026-007. Thay đổi: {TA yêu cầu: 5 → 3; Ngày bắt đầu: 05/04 → 12/04; Ghi chú: bổ sung sau phản hồi Manager lần 2}.',
   '2026-04-01 09:00:00'),
  (1,'REJECT_REQUEST',12,7,
   'Manager Nguyen Van Minh đã từ chối yêu cầu REQ-2026-007 lần 1. Lý do: Thời gian tổ chức trùng lịch nội bộ FSTEM ngày 05/04/2026.',
   '2026-03-18 10:00:00'),
  (1,'REJECT_REQUEST',12,7,
   'Manager Nguyen Van Minh đã từ chối yêu cầu REQ-2026-007 lần 2. Lý do: Số lượng TA yêu cầu (5) vượt khả năng cung ứng, vui lòng giảm xuống 3.',
   '2026-03-25 14:00:00'),
  (1,'APPROVE_REQUEST',12,1,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-001. Đã tạo 3 session và 3 reservation.',
   '2026-03-13 09:00:00'),
  (1,'APPROVE_REQUEST',12,2,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-002. Đã tạo 2 session.',
   '2026-03-18 10:00:00'),
  (1,'APPROVE_REQUEST',12,3,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-003. Đã tạo 3 session và 3 reservation.',
   '2026-03-25 09:00:00'),
  (1,'APPROVE_REQUEST',12,4,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-004. Đã tạo 2 session.',
   '2026-03-27 14:00:00'),
  (1,'APPROVE_REQUEST',12,5,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-005. Đã tạo 2 session.',
   '2026-03-30 09:00:00'),
  (1,'APPROVE_REQUEST',12,6,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-006. Đã tạo 2 session và 2 reservation.',
   '2026-03-26 09:00:00'),
  (1,'APPROVE_REQUEST',12,9,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-009. Đã tạo 3 session.',
   '2026-03-13 14:00:00'),
  (1,'CANCEL_REQUEST',12,2,
   'Manager Nguyen Van Minh đã hủy yêu cầu REQ-2026-002. Lý do: Trường yêu cầu đổi lịch sang tháng 4. Đã hủy 2 session (Assigned → Cancelled).',
   '2026-03-27 15:00:00'),

  -- ===== entity_type=13: SESSION =====
  (5,'UPDATE_SESSION',13,6,
   'PC Tran Minh Duc đã cập nhật thông tin buổi học (SessionId: 6). Thay đổi: {Địa điểm: "NTMK - Lab 201" → "NTMK - Lab 203"}.',
   '2026-03-23 14:00:00'),
  (5,'UPDATE_SESSION',13,9,
   'PC Tran Minh Duc đã cập nhật thông tin buổi học (SessionId: 9). Thay đổi: {Ghi chú: "" → "Dobot pick-and-place Python SDK"}.',
   '2026-03-26 10:00:00'),
  (1,'CANCEL_SESSION',13,4,
   'Manager Nguyen Van Minh đã hủy buổi học (SessionId: 4) - Buổi 1 REQ-2026-002 do Request bị hủy.',
   '2026-03-27 15:01:00'),
  (1,'CANCEL_SESSION',13,5,
   'Manager Nguyen Van Minh đã hủy buổi học (SessionId: 5) - Buổi 2 REQ-2026-002 do Request bị hủy.',
   '2026-03-27 15:02:00'),
  (1,'CANCEL_SESSION',13,21,
   'Manager Nguyen Van Minh đã hủy buổi học (SessionId: 21) - Buổi 3 REQ-2026-009 do trường tổ chức sự kiện nội bộ.',
   '2026-03-24 10:00:00'),

  -- ===== entity_type=14: SKILL =====
  (1,'CREATE_SKILL',14,1,'Nguyen Van Minh đã tạo kỹ năng "Lap trinh Python" (ID: 1).','2026-01-10 09:00:00'),
  (1,'UPDATE_SKILL',14,9,
   'Nguyen Van Minh đã cập nhật thông tin kỹ năng "Computer Vision & OpenCV" (ID: 9). Thay đổi: {Mô tả: cũ → "Nhan dien vat the, tracking, xu ly anh realtime"}.',
   '2026-01-15 10:00:00'),
  (1,'ACTIVATE_SKILL',14,12,'Nguyen Van Minh đã kích hoạt kỹ năng "Bao tri drone & thiet bi" (ID: 12).','2026-01-16 09:00:00'),
  (1,'DEACTIVATE_SKILL',14,12,'Nguyen Van Minh đã vô hiệu hóa kỹ năng "Bao tri drone & thiet bi" (ID: 12).','2026-01-14 11:00:00'),
  (6,'ASSIGN_SKILL',14,9,
   'Le Anh Khoa đã gán kỹ năng "Computer Vision & OpenCV" (SkillId: 9) cho Bui Van Hung (MemberId: 10).',
   '2026-02-01 09:00:00'),

  -- ===== entity_type=15: SUBJECT_SESSION =====
  (1,'CREATE_SUBJECT_SESSION',15,1,
   'Nguyen Van Minh đã tạo buổi học mẫu "Drone CB - B1: Ly thuyet & Quy dinh" (ID: 1) cho môn SUB-D01.',
   '2026-01-10 10:00:00'),
  (1,'UPDATE_SUBJECT_SESSION',15,6,
   'Nguyen Van Minh đã cập nhật buổi học mẫu (ID: 6). Thay đổi: {Thời lượng: "1.5 hours" → "2 hours"}.',
   '2026-01-20 11:00:00'),
  (1,'DELETE_SUBJECT_SESSION',15,99,
   'Nguyen Van Minh đã xóa buổi học mẫu (ID: 99) của môn SUB-D03.',
   '2026-01-18 14:00:00'),

  -- ===== entity_type=16: SUBJECT =====
  (1,'CREATE_SUBJECT',16,1,
   'Nguyen Van Minh đã tạo môn học "Co ban ve Drone" (Code: SUB-D01). TopicId: 1.',
   '2026-01-10 09:15:00'),
  (1,'UPDATE_SUBJECT',16,5,
   'Nguyen Van Minh đã cập nhật thông tin môn học "Drone va Computer Vision" (Code: SUB-D05). Thay đổi: {TopicId: 2 → 8}.',
   '2026-01-18 10:00:00'),
  (1,'ACTIVATE_SUBJECT',16,10,'Nguyen Van Minh đã kích hoạt môn học "Computer Vision cho Robot" (Code: SUB-A05).','2026-01-12 09:00:00'),
  (1,'DEACTIVATE_SUBJECT',16,10,'Nguyen Van Minh đã vô hiệu hóa môn học "Computer Vision cho Robot" (Code: SUB-A05).','2026-01-11 15:00:00'),

  -- ===== entity_type=17: TASK_REPORT =====
  (8,'CREATE_TASK_REPORT',17,1,
   'Vu Hoang Long đã tạo task report "Bao cao Drone CB S1 - Le Quy Don" (ID: 1) với 2 expense.',
   '2026-03-18 11:00:00'),
  (16,'CREATE_TASK_REPORT',17,2,
   'Phan Van An đã tạo task report "Bao cao TA - Drone CB S1 - Le Quy Don" (ID: 2) với 1 expense.',
   '2026-03-18 11:30:00'),
  (8,'CREATE_TASK_REPORT',17,3,
   'Vu Hoang Long đã tạo task report "Bao cao Drone CB S2 - Le Quy Don" (ID: 3) với 1 expense.',
   '2026-03-20 11:00:00'),
  (8,'CREATE_TASK_REPORT',17,4,
   'Vu Hoang Long đã tạo task report "Bao cao Drone CB S3 - Le Quy Don" (ID: 4) với 1 expense.',
   '2026-03-22 11:00:00'),
  (10,'CREATE_TASK_REPORT',17,5,
   'Bui Van Hung đã tạo task report "Bao cao Drone SDK S1 - Phan Dang Luu" (ID: 5) với 1 expense.',
   '2026-03-18 16:00:00'),
  (10,'CREATE_TASK_REPORT',17,6,
   'Bui Van Hung đã tạo task report "Bao cao Drone SDK S2 - Phan Dang Luu" (ID: 6) với 2 expense.',
   '2026-03-20 16:00:00'),
  (8,'UPDATE_TASK_REPORT',17,3,
   'Vu Hoang Long đã cập nhật task report (ID: 3). Thay đổi: {Expense mua bang dinh: bổ sung hóa đơn và nộp lại}.',
   '2026-03-22 09:00:00'),
  (8,'DELETE_TASK_REPORT',17,99,
   'Vu Hoang Long đã xóa task report (ID: 99) cùng 0 expense.',
   '2026-03-18 10:30:00'),

  -- ===== entity_type=18: TEAM =====
  (1,'CREATE_TEAM',18,1,
   'Nguyen Van Minh đã tạo team (ID: 1, Name: ''Team Drone & UAV'', LeaderName: Le Anh Khoa (Id: 6)).',
   '2026-01-10 08:00:00'),
  (1,'CREATE_TEAM',18,2,
   'Nguyen Van Minh đã tạo team (ID: 2, Name: ''Team Arm Bot'', LeaderName: Pham Thi Ngoc (Id: 7)).',
   '2026-01-10 08:10:00'),
  (1,'UPDATE_TEAM',18,1,
   'Nguyen Van Minh đã cập nhật team "Team Drone & UAV" (ID: 1). Thay đổi: {Topic thêm: TopicId 9 - Lap trinh Python}.',
   '2026-01-20 09:00:00'),
  (1,'REMOVE_TEAM_MEMBERS',18,1,
   'Nguyen Van Minh đã xóa thành viên Luu Van Em (ID: 20) khỏi team (TeamId: 1).',
   '2026-02-15 10:00:00'),
  (1,'DELETE_TEAM',18,99,
   'Nguyen Van Minh đã xóa team "Test Team" (TeamId: 99).',
   '2026-01-09 16:00:00'),

  -- ===== entity_type=19: TOPIC =====
  (1,'CREATE_TOPIC',19,1,'Nguyen Van Minh đã tạo topic "Drone & UAV" (ID: 1).','2026-01-10 08:30:00'),
  (1,'UPDATE_TOPIC',19,8,
   'Nguyen Van Minh đã cập nhật topic (ID: 8). Thay đổi: Tên chủ đề: "Xu ly anh" thành "Xu ly hinh anh". Mô tả: cũ thành mới.',
   '2026-01-15 09:30:00'),
  (1,'ACTIVATE_TOPIC',19,10,'Nguyen Van Minh đã kích hoạt topic "Thiet ke 3D" (ID: 10).','2026-01-12 10:00:00'),
  (1,'DEACTIVATE_TOPIC',19,10,
   'Nguyen Van Minh đã vô hiệu hóa topic "Thiet ke 3D" (ID: 10). Liên kết bị ảnh hưởng: Subject: 0, Team: 0, EventSession: 0.',
   '2026-01-11 16:00:00'),
  (1,'DELETE_TOPIC',19,99,'Nguyen Van Minh đã xóa topic "Test Topic" (ID: 99).','2026-01-09 15:00:00'),

  -- ===== entity_type=20: TRANSACTION =====
  (1,'CREATE_TRANSACTION',20,1,
   'Nguyen Van Minh đã tạo transaction (ID: 1) - Chi phí: 150.000 VND cho "Van chuyen thiet bi S1". Wallet: Quy Team Drone & UAV.',
   '2026-03-19 09:00:00'),
  (8,'CREATE_TRANSACTION',20,8,
   'Vu Hoang Long đã tạo transaction (ID: 8) - Đóng góp: 200.000 VND vào Quy Dong Gop Member tháng 3/2026.',
   '2026-03-09 08:00:00'),
  (1,'UPDATE_TRANSACTION',20,5,
   'Nguyen Van Minh đã cập nhật transaction (ID: 5). Thay đổi: {Mô tả: "Mua canh quat" → "Mua canh quat thay the cho DJI Tello bi hong sau S2"}.',
   '2026-03-21 14:05:00'),
  (1,'APPROVE_TRANSACTION',20,1,
   'Nguyen Van Minh đã phê duyệt transaction (ID: 1) - Expense 150.000 VND van chuyen S1. Wallet Quy Team Drone cập nhật.',
   '2026-03-19 09:01:00'),
  (1,'REJECT_TRANSACTION',20,4,
   'Nguyen Van Minh đã từ chối transaction liên quan đến Expense mua bang dinh 90.000 VND. Lý do: thiếu hóa đơn hợp lệ.',
   '2026-03-21 10:00:00');

   -- =========================================================
--  PATCH: Thêm Team 3 & Team 4
--  Chạy SAU khi đã chạy DataSample.sql gốc
--
--  Team 3 – AI & Computer Vision (team_id=3)
--    TL:      member_id=26 | Nguyen Hoang Bach  | user_id=26
--    Teacher: member_id=27 | Le Thi Thu Hang    | user_id=27
--    Teacher: member_id=28 | Vo Minh Khoi       | user_id=28
--    TA:      member_id=29 | Pham Thi Lan Anh   | user_id=29
--    TA:      member_id=30 | Dao Van Phuc        | user_id=30
--
--  Team 4 – Electronics & Embedded (team_id=4)
--    TL:      member_id=31 | Tran Duc Hieu       | user_id=31
--    Teacher: member_id=32 | Nguyen Thi Kim Chi  | user_id=32
--    Teacher: member_id=33 | Bui Thanh Lam       | user_id=33
--    TA:      member_id=34 | Do Thi Quynh        | user_id=34
--    TA:      member_id=35 | Ly Van Thanh        | user_id=35
--
--  Topic trùng vs team cũ (để test 2 team cùng phụ trách 1 session):
--    Team 3: topic 8(Xu ly hinh anh), 9(Lap trinh Python)  ← trùng team 1
--            topic 7(Dien tu & Nhung), 10(Thiet ke 3D)      ← mới
--    Team 4: topic 7(Dien tu & Nhung), 9(Lap trinh Python)  ← trùng team 2 & 3
--            topic 2(Lap trinh Drone), 6(Lap trinh ROS)      ← trùng team 1 & 2
-- =========================================================

-- =========================
-- 1) USERS mới (user_id=26..35)
-- =========================
INSERT INTO users (email, password_hash, is_active, role_id) VALUES
  ('tl.ai@fpt.edu.vn',            '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 2),  -- 26: TL Team3
  ('teacher.ai1@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),  -- 27
  ('teacher.ai2@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),  -- 28
  ('ta.ai1@fpt.edu.vn',           '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),  -- 29
  ('ta.ai2@fpt.edu.vn',           '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),  -- 30
  ('tl.embedded@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 2),  -- 31: TL Team4
  ('teacher.embedded1@fpt.edu.vn','$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),  -- 32
  ('teacher.embedded2@fpt.edu.vn','$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),  -- 33
  ('ta.embedded1@fpt.edu.vn',     '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),  -- 34
  ('ta.embedded2@fpt.edu.vn',     '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5);  -- 35

-- =========================
-- 2) TEAMS mới (team_id=3,4) — chưa có leader, set sau
-- =========================
INSERT INTO teams (team_name) VALUES
  ('Team AI & Computer Vision'),  -- team_id=3
  ('Team Electronics & Embedded');-- team_id=4

-- =========================
-- 3) MEMBERS mới (member_id=26..35)
-- =========================
INSERT INTO members (user_id, team_id, full_name, phone, address, cin, bank_code, bank_name, tax_number) VALUES
  -- Team 3: AI & CV
  (26, 3, 'Nguyen Hoang Bach',  '0902111001', '15 Hai Ba Trung, Q1, TP.HCM',        '079201020001', 'VCB',  'Vietcombank', NULL),        -- TL  m=26
  (27, 3, 'Le Thi Thu Hang',    '0902111002', '27 Nam Ky Khoi Nghia, Q3, TP.HCM',   '079201020002', 'TCB',  'Techcombank', '8201120001'), -- Teacher m=27
  (28, 3, 'Vo Minh Khoi',       '0902111003', '39 Pasteur, Q3, TP.HCM',             '079201020003', 'ACB',  'ACB',         '8201120002'), -- Teacher m=28
  (29, 3, 'Pham Thi Lan Anh',   '0902111004', '51 Nguyen Thi Minh Khai, Q3, TP.HCM','079201020004', 'MB',   'MB Bank',     NULL),         -- TA      m=29
  (30, 3, 'Dao Van Phuc',       '0902111005', '63 Dien Bien Phu, BT, TP.HCM',       '079201020005', 'BIDV', 'BIDV',        NULL),         -- TA      m=30

  -- Team 4: Electronics & Embedded
  (31, 4, 'Tran Duc Hieu',      '0902222001', '18 Vo Thi Sau, Q3, TP.HCM',          '079201030001', 'VCB',  'Vietcombank', NULL),         -- TL  m=31
  (32, 4, 'Nguyen Thi Kim Chi', '0902222002', '30 Nguyen Dinh Chieu, Q3, TP.HCM',   '079201030002', 'TCB',  'Techcombank', '8201130001'), -- Teacher m=32
  (33, 4, 'Bui Thanh Lam',      '0902222003', '42 Le Quy Don, Q3, TP.HCM',          '079201030003', 'MB',   'MB Bank',     '8201130002'), -- Teacher m=33
  (34, 4, 'Do Thi Quynh',       '0902222004', '54 Tran Quoc Thao, Q3, TP.HCM',      '079201030004', 'VCB',  'Vietcombank', NULL),         -- TA      m=34
  (35, 4, 'Ly Van Thanh',       '0902222005', '66 Cong Quynh, Q1, TP.HCM',          '079201030005', 'ACB',  'ACB',         NULL);         -- TA      m=35

-- Set team leaders
UPDATE teams SET leader_member_id = 26 WHERE team_id = 3;
UPDATE teams SET leader_member_id = 31 WHERE team_id = 4;

-- =========================
-- 4) MEMBER_SKILLS (bao gồm TL)
-- Skills:
--  1=Python, 2=C/C++, 3=ROS/ROS2, 4=Tello SDK, 5=Mission Planner,
--  6=FPV, 7=Kinematics, 8=Dobot/uArm, 9=CV&OpenCV, 10=Thiet ke mach,
--  11=3D Fusion360, 12=Bao tri drone, 13=Thuyet trinh, 14=Quan ly lop, 15=An toan
-- =========================
INSERT INTO member_skills (member_id, skill_id, is_active) VALUES
  -- TL Team 3: Nguyen Hoang Bach — CV, Python, ROS, thuyết trình, quản lý lớp
  (26,  1, true),(26,  3, true),(26,  9, true),(26, 13, true),(26, 14, true),(26, 15, true),

  -- Teacher AI 1: Le Thi Thu Hang — CV, Python, ROS, 3D, an toàn
  (27,  1, true),(27,  3, true),(27,  9, true),(27, 11, true),(27, 15, true),

  -- Teacher AI 2: Vo Minh Khoi — CV, C/C++, thiet ke mach, thuyết trình, an toàn
  (28,  2, true),(28,  9, true),(28, 10, true),(28, 13, true),(28, 15, true),

  -- TA AI 1: Pham Thi Lan Anh — Python, CV, quản lý lớp, an toàn
  (29,  1, true),(29,  9, true),(29, 14, true),(29, 15, true),

  -- TA AI 2: Dao Van Phuc — Python, ROS, CV, an toàn
  (30,  1, true),(30,  3, true),(30,  9, true),(30, 15, true),

  -- TL Team 4: Tran Duc Hieu — C/C++, Arduino/mạch, ROS, thuyết trình, quản lý lớp
  (31,  1, true),(31,  2, true),(31,  3, true),(31, 10, true),(31, 13, true),(31, 14, true),

  -- Teacher Embedded 1: Nguyen Thi Kim Chi — C/C++, mạch, Tello SDK, Python, an toàn
  (32,  1, true),(32,  2, true),(32,  4, true),(32, 10, true),(32, 15, true),

  -- Teacher Embedded 2: Bui Thanh Lam — C/C++, ROS, mạch, 3D Fusion, thuyết trình
  (33,  2, true),(33,  3, true),(33, 10, true),(33, 11, true),(33, 13, true),

  -- TA Embedded 1: Do Thi Quynh — C/C++, Python, mạch, an toàn
  (34,  1, true),(34,  2, true),(34, 10, true),(34, 15, true),

  -- TA Embedded 2: Ly Van Thanh — C/C++, ROS, Python, an toàn
  (35,  1, true),(35,  2, true),(35,  3, true),(35, 15, true);

-- =========================
-- 5) TEAM_TOPICS
-- Topic IDs:
--  1=Drone&UAV, 2=Lap trinh Drone, 3=An toan bay, 4=Canh tay Robot,
--  5=Dong hoc Robot, 6=Lap trinh ROS, 7=Dien tu&Nhung,
--  8=Xu ly hinh anh, 9=Lap trinh Python, 10=Thiet ke 3D
--
-- Team 3 – AI & CV:
--   topic 8 ← trùng Team 1 (Drone) + Team 2 (ArmBot)
--   topic 9 ← trùng Team 1 (Drone)
--   topic 7 ← trùng Team 2 (ArmBot) + mới vs Team 1
--   topic 10 ← mới (chỉ Team 3)
--
-- Team 4 – Embedded:
--   topic 9 ← trùng Team 1 + Team 3
--   topic 7 ← trùng Team 2 + Team 3
--   topic 2 ← trùng Team 1 (Drone)
--   topic 6 ← trùng Team 2 (ArmBot)
-- =========================
INSERT INTO team_topics (team_id, topic_id, is_active) VALUES
  -- Team 3: AI & CV
  (3, 8,  true),  -- Xu ly hinh anh       ← cùng Team 1 & 2
  (3, 9,  true),  -- Lap trinh Python      ← cùng Team 1
  (3, 7,  true),  -- Dien tu & Nhung       ← cùng Team 2
  (3, 10, true),  -- Thiet ke 3D           ← chỉ Team 3

  -- Team 4: Embedded
  (4, 9,  true),  -- Lap trinh Python      ← cùng Team 1 & 3
  (4, 7,  true),  -- Dien tu & Nhung       ← cùng Team 2 & 3
  (4, 2,  true),  -- Lap trinh Drone       ← cùng Team 1
  (4, 6,  true);  -- Lap trinh ROS         ← cùng Team 2

-- =========================================================
-- 6) SESSION MỚI để test 2 team mới cùng phụ trách
--    REQ-010: PUBLISHED — 1 session được phân cho Team 3 + Team 4
--    (session_id=22 — sau 21 session của data gốc)
--
--    Kịch bản: PC1 tạo request dạy về AI + Embedded cho trường THPT
--    Session duy nhất cần 2 Teacher + 2 TA → Manager phân:
--      Team 3 (AI): 1 Teacher + 1 TA
--      Team 4 (Embedded): 1 Teacher + 1 TA
-- =========================================================

-- REQUEST mới REQ-010
INSERT INTO requests (
  program_coordinator_id, subject_id, course_id, event_id,
  start_date, sessions_required, request_code, request_name,
  customer_name, note, reason, status,
  approved_at, approved_by_member_id,
  created_at, updated_at
) VALUES
  (4, NULL, NULL, NULL, '2026-04-09', 1,
   'REQ-2026-010',
   'AI & Embedded STEM - THPT Nguyen Huu Tho',
   'THPT Nguyen Huu Tho Q7',
   'Buoi demo ket hop Computer Vision va lap trinh nhung cho hoc sinh lop 11-12.',
   NULL, 5,
   '2026-03-30 14:00:00', 1,
   '2026-03-28 10:00:00', '2026-04-01 11:00:00');

-- SESSION REQ-010 (session_id=22)
INSERT INTO sessions (
  request_id, session_no, start_at, end_at,
  notes, status, subject_session_id, event_session_id,
  teachers_required, tas_required,
  location, is_online, created_at, updated_at
) VALUES
  (10, 1, '2026-04-09 08:00:00', '2026-04-09 11:00:00',
   'Demo: nhan dien vat the bang CV + dieu khien mach nhung theo ket qua nhan dien. 2 team cung tham gia.',
   6,
   NULL, NULL, 2, 2,
   'THPT Nguyen Huu Tho - Phong STEM', false,
   '2026-03-28 10:00:00', '2026-04-01 11:00:00');

-- RESERVATION cho session 22
INSERT INTO reservations (created_by_member_id, start_at, end_at, created_at) VALUES
  (1, '2026-04-09 07:30:00', '2026-04-09 11:30:00', '2026-03-30 14:30:00');  -- id=11

-- Equipment reservation: TV#1 + RPi#1 + Arduino#1 (không trùng lịch)
INSERT INTO equipment_reservations (reservation_id, equipment_id, is_temporarily_cancelled) VALUES
  (11, 13, false),  -- RPi#1
  (11, 15, false),  -- Arduino#1
  (11, 19, false);  -- TV#1

-- Gán reservation cho session 22
UPDATE sessions SET reservation_id = 11 WHERE session_id = 22;

-- TEAM_SESSIONS: cả Team 3 và Team 4 cùng phụ trách session 22
INSERT INTO team_sessions (team_id, session_id, teachers_required, tas_required) VALUES
  (3, 22, 1, 1),  -- Team AI: 1 Teacher + 1 TA
  (4, 22, 1, 1);  -- Team Embedded: 1 Teacher + 1 TA

-- ASSIGNMENTS session 22
-- Team 3 (AI): Teacher=Le Thi Thu Hang(27), TA=Pham Thi Lan Anh(29), assigned_by TL3(26)
-- Team 4 (Embedded): Teacher=Nguyen Thi Kim Chi(32), TA=Do Thi Quynh(34), assigned_by TL4(31)
INSERT INTO assignments (
  session_id, staff_member_id, staff_role, status,
  assigned_by_member_id, assigned_at,
  approved_by_member_id, approved_at, reason
) VALUES
  (22, 27, 'teacher', 2, 26, '2026-03-31 09:00:00', 1, '2026-04-01 09:00:00', NULL),
  (22, 29, 'ta',      2, 26, '2026-03-31 09:05:00', 1, '2026-04-01 09:05:00', NULL),
  (22, 32, 'teacher', 2, 31, '2026-03-31 10:00:00', 1, '2026-04-01 09:10:00', NULL),
  (22, 34, 'ta',      2, 31, '2026-03-31 10:05:00', 1, '2026-04-01 09:15:00', NULL);

-- ATTENDANCE session 22 (ASSIGNED, chưa diễn ra → checkin null)
INSERT INTO attendance (member_id, session_id, checkin_at, checkout_at, attendance_by_member_id, note) VALUES
  (27, 22, NULL, NULL, 26, NULL),
  (29, 22, NULL, NULL, 26, NULL),
  (32, 22, NULL, NULL, 31, NULL),
  (34, 22, NULL, NULL, 31, NULL);

-- CONTRACT cho session 22
INSERT INTO contracts (created_by_member_id, session_id, amount, contract_code, is_paid, created_at, updated_at) VALUES
  (26, 22, 5000000, 'CTR-2026-010-S1', false, '2026-03-30 15:00:00', '2026-03-30 15:00:00');

-- =========================================================
-- 7) NOTIFICATIONS cho team mới & REQ-010
-- =========================================================
INSERT INTO notifications (member_id, type, title, message, created_at, read_at) VALUES
  (4,  'REQUEST',    'REQ-010 da duoc phe duyet',
   'REQ-2026-010 AI & Embedded STEM - THPT Nguyen Huu Tho da duoc phe duyet. 1 session can phan cong 2 team.',
   '2026-03-30 14:05:00', '2026-03-30 14:30:00'),
  (26, 'REQUEST',    'REQ-010 can phan cong - Team AI & CV',
   'REQ-2026-010 da duoc phe duyet. Team AI & CV can cung cap 1 Teacher + 1 TA cho session ngay 01/04/2026.',
   '2026-03-30 14:10:00', '2026-03-30 15:00:00'),
  (31, 'REQUEST',    'REQ-010 can phan cong - Team Embedded',
   'REQ-2026-010 da duoc phe duyet. Team Embedded can cung cap 1 Teacher + 1 TA cho session ngay 01/04/2026.',
   '2026-03-30 14:10:00', '2026-03-30 15:30:00'),
  (27, 'ASSIGNMENT', 'Ban duoc phan cong day buoi hoc',
   'TL Nguyen Hoang Bach phan cong ban day buoi REQ-2026-010 tai THPT Nguyen Huu Tho ngay 01/04/2026.',
   '2026-03-31 09:05:00', '2026-03-31 09:30:00'),
  (29, 'ASSIGNMENT', 'Ban duoc phan cong lam TA',
   'TL Nguyen Hoang Bach phan cong ban lam TA buoi REQ-2026-010 tai THPT Nguyen Huu Tho ngay 01/04/2026.',
   '2026-03-31 09:10:00', '2026-03-31 10:00:00'),
  (32, 'ASSIGNMENT', 'Ban duoc phan cong day buoi hoc',
   'TL Tran Duc Hieu phan cong ban day buoi REQ-2026-010 tai THPT Nguyen Huu Tho ngay 01/04/2026.',
   '2026-03-31 10:05:00', '2026-03-31 10:30:00'),
  (34, 'ASSIGNMENT', 'Ban duoc phan cong lam TA',
   'TL Tran Duc Hieu phan cong ban lam TA buoi REQ-2026-010 tai THPT Nguyen Huu Tho ngay 01/04/2026.',
   '2026-03-31 10:10:00', '2026-03-31 11:00:00'),
  (27, 'ASSIGNMENT', 'Phan cong duoc Manager phe duyet',
   'Manager da phe duyet phan cong cua ban cho REQ-2026-010 session 01/04/2026.',
   '2026-04-01 09:05:00', '2026-04-01 09:30:00'),
  (32, 'ASSIGNMENT', 'Phan cong duoc Manager phe duyet',
   'Manager da phe duyet phan cong cua ban cho REQ-2026-010 session 01/04/2026.',
   '2026-04-01 09:15:00', '2026-04-01 10:00:00');

-- =========================================================
-- 8) AUDIT LOGS cho team mới & REQ-010
-- =========================================================
INSERT INTO audit_logs (user_id, action, entity_type, entity_id, description, created_at) VALUES
  -- Tạo team
  (1, 'CREATE_TEAM', 18, 3,
   'Nguyen Van Minh đã tạo team (ID: 3, Name: ''Team AI & Computer Vision'', LeaderName: Nguyen Hoang Bach (Id: 26)).',
   '2026-03-28 08:00:00'),
  (1, 'CREATE_TEAM', 18, 4,
   'Nguyen Van Minh đã tạo team (ID: 4, Name: ''Team Electronics & Embedded'', LeaderName: Tran Duc Hieu (Id: 31)).',
   '2026-03-28 08:15:00'),
  -- Tạo user cho TL mới
  (1, 'CREATE_USER', 10, 26,
   'Nguyen Van Minh đã tạo user ''tl.ai@fpt.edu.vn'' với roleId 2. MemberInfo: Nguyen Hoang Bach - Team AI & Computer Vision.',
   '2026-03-28 08:05:00'),
  (1, 'CREATE_USER', 10, 31,
   'Nguyen Van Minh đã tạo user ''tl.embedded@fpt.edu.vn'' với roleId 2. MemberInfo: Tran Duc Hieu - Team Electronics & Embedded.',
   '2026-03-28 08:20:00'),
  -- REQ-010
  (4, 'CREATE_REQUEST', 12, 10,
   'PC Nguyen Thi Hoa đã tạo yêu cầu REQ-2026-010 "AI & Embedded STEM - THPT Nguyen Huu Tho". Số buổi: 1.',
   '2026-03-28 10:00:00'),
  (1, 'APPROVE_REQUEST', 12, 10,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-010. Đã tạo 1 session, phân 2 team (Team AI + Team Embedded).',
   '2026-03-30 14:00:00'),
  -- Reservation
  (1, 'CREATE_RESERVATION', 8, 11,
   'Nguyen Van Minh đã tạo lịch đặt thiết bị (ReservationId: 11) từ 01/04/2026 07:30 đến 11:30. Thiết bị: EQ-RPI-001, EQ-ARD-001, EQ-TV-001. Session: Buổi 1 - REQ-2026-010.',
   '2026-03-30 14:30:00'),
  -- Assignments Team 3
  (26, 'ASSIGN_MEMBER', 1, 36,
   'Team Leader Nguyen Hoang Bach đã phân công Le Thi Thu Hang (MemberId: 27) dạy buổi 1 - REQ-2026-010',
   '2026-03-31 09:00:00'),
  (26, 'ASSIGN_MEMBER', 1, 37,
   'Team Leader Nguyen Hoang Bach đã phân công Pham Thi Lan Anh (MemberId: 29) dạy buổi 1 - REQ-2026-010',
   '2026-03-31 09:05:00'),
  -- Assignments Team 4
  (31, 'ASSIGN_MEMBER', 1, 38,
   'Team Leader Tran Duc Hieu đã phân công Nguyen Thi Kim Chi (MemberId: 32) dạy buổi 1 - REQ-2026-010',
   '2026-03-31 10:00:00'),
  (31, 'ASSIGN_MEMBER', 1, 39,
   'Team Leader Tran Duc Hieu đã phân công Do Thi Quynh (MemberId: 34) dạy buổi 1 - REQ-2026-010',
   '2026-03-31 10:05:00'),
  -- Manager duyệt
  (1, 'APPROVE_ASSIGNMENT', 1, 36,
   'Manager Nguyen Van Minh đã phê duyệt phân công Le Thi Thu Hang (MemberId: 27) dạy buổi 1 - REQ-2026-010',
   '2026-04-01 09:00:00'),
  (1, 'APPROVE_ASSIGNMENT', 1, 37,
   'Manager Nguyen Van Minh đã phê duyệt phân công Pham Thi Lan Anh (MemberId: 29) dạy buổi 1 - REQ-2026-010',
   '2026-04-01 09:05:00'),
  (1, 'APPROVE_ASSIGNMENT', 1, 38,
   'Manager Nguyen Van Minh đã phê duyệt phân công Nguyen Thi Kim Chi (MemberId: 32) dạy buổi 1 - REQ-2026-010',
   '2026-04-01 09:10:00'),
  (1, 'APPROVE_ASSIGNMENT', 1, 39,
   'Manager Nguyen Van Minh đã phê duyệt phân công Do Thi Quynh (MemberId: 34) dạy buổi 1 - REQ-2026-010',
   '2026-04-01 09:15:00');

-- =========================================================
-- Z) REFRESH MEDIA URLS + SHIFTED TIMELINE TO CURRENT WINDOW
-- Ghi chú:
-- - Toàn bộ mốc ngày trong file đã được dời +3 ngày để bám sát ngày hiện tại 01/04/2026

UPDATE members
SET avatar_url = CASE ((member_id - 1) % 4)
  WHEN 0 THEN 'https://ss-images.saostar.vn/wp700/2025/9/29/pc/1759129653585/oherdff6f31-il3unguxwj2-6ybnybrlvv3.jpg'
  WHEN 1 THEN 'https://cdn2.tuoitre.vn/thumb_w/480/471584752817336320/2025/7/16/base64-1752649945128360338005.jpeg'
  WHEN 2 THEN 'https://ss-images.saostar.vn/wp700/2026/2/25/pc/1771987745028/dcrywkozfh1-0z9s623xx52-6r24jlja6z3.jpg'
  ELSE 'https://www.zhivagogifts.ie/cdn/shop/articles/240302-tzuyu-instagram-update-new-new-v0-23n4cjf0vwlc1_0a8d48fc-e9a2-4a7c-a685-be330ac7bf5d.jpg?v=1772922443'
END;

UPDATE equipment
SET img_link = CASE ((equipment_id - 1) % 2)
  WHEN 0 THEN 'https://www.ssla.co.uk/wp-content/uploads/2020/08/robot.jpg'
  ELSE 'https://babyborn.vn/Images/PostImage/1-19.jpg'
END;

UPDATE expenses
SET payment_img = 'https://static.vivnpay.vn/202304041658/su-dung-vi-dien-tu-vnpay-de-thanh-toan-tien-dien-nhanh-chong.jpg'
WHERE payment_img IS NULL;

UPDATE contributions
SET payment_img = 'https://static.vivnpay.vn/202304041658/su-dung-vi-dien-tu-vnpay-de-thanh-toan-tien-dien-nhanh-chong.jpg'
WHERE payment_img IS NULL;

-- Đồng bộ note mô tả đang diễn ra hôm nay cho session ONGOING
UPDATE sessions
SET notes = REPLACE(notes, '29/03', '01/04')
WHERE status = 8;

-- Đồng bộ một số reason/note văn bản phổ biến sau khi dời lịch +3 ngày
UPDATE requests
SET reason = REPLACE(reason, '05/04/2026', '08/04/2026')
WHERE reason IS NOT NULL;

UPDATE requests
SET note = REPLACE(note, '12/04', '15/04')
WHERE request_code = 'REQ-2026-007';
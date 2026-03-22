-- =========================================================
--  STOMS - Sample Data Insert Script (v5 - FIXED LOGIC)
--  Ngày hiện tại: 20/03/2026
--  Phạm vi thời gian: ±2 tuần (06/03/2026 ~ 03/04/2026)
--
--  CASES bao gồm:
--  REQ-001: COMPLETED  (sessions done, attendance, task_report, expense)
--  REQ-002: CANCELLED  (manager cancel sau Published)
--  REQ-003: PUBLISHED  (all sessions Assigned, 1 session có 2 team)
--  REQ-004: ASSIGNING  (1 session AssignmentRejected → đang sửa)
--  REQ-005: PENDING    (bị Reject Lần 1 + Lần 2 → PC sửa → về Pending)
--  REQ-006: PENDING    (vừa tạo, chưa duyệt)
--  Borrowing: RETURNED, BORROWED, OVERDUE, item LOST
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
-- user_id=2  : equipment manager 1
-- user_id=3  : equipment manager 2
-- user_id=4  : PC1
-- user_id=5  : PC2
-- user_id=6  : TL Drone (team 1)
-- user_id=7  : TL ArmBot (team 2)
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
-- C) TEAMS (tạo trước, set leader sau khi có member)
-- =========================
INSERT INTO teams (team_name) VALUES
  ('Team Drone & UAV'),   -- team_id=1
  ('Team Arm Bot');       -- team_id=2


-- =========================
-- D) MEMBERS
-- Tất cả user đều có member record
-- member_id=1  : Manager          (user=1,  team=NULL)
-- member_id=2  : EquipMgr1        (user=2,  team=NULL)
-- member_id=3  : EquipMgr2        (user=3,  team=NULL)
-- member_id=4  : PC1              (user=4,  team=NULL)
-- member_id=5  : PC2              (user=5,  team=NULL)
-- member_id=6  : TL Drone         (user=6,  team=1)
-- member_id=7  : TL ArmBot        (user=7,  team=2)
-- member_id=8..11  : Teacher Drone 1-4  (team=1)
-- member_id=12..15 : Teacher ArmBot 1-4 (team=2)
-- member_id=16..20 : TA Drone 1-5       (team=1)
-- member_id=21..25 : TA ArmBot 1-5      (team=2)
-- =========================
INSERT INTO members (user_id, team_id, full_name, phone, address, cin, bank_code, bank_name, tax_number) VALUES
  -- member_id=1: Manager
  (1,  NULL, 'Nguyen Van Minh',    '0901000001', '1 Le Duan, Q1, TP.HCM',                '079201000001', 'VCB',  'Vietcombank', NULL),
  -- member_id=2: Equipment Manager 1
  (2,  NULL, 'Tran Quoc Bao',      '0901000002', '5 Nguyen Hue, Q1, TP.HCM',             '079201000002', 'VCB',  'Vietcombank', NULL),
  -- member_id=3: Equipment Manager 2
  (3,  NULL, 'Nguyen Lan Anh',     '0901000003', '10 Dong Khoi, Q1, TP.HCM',             '079201000003', 'TCB',  'Techcombank', NULL),
  -- member_id=4: PC1
  (4,  NULL, 'Nguyen Thi Hoa',     '0901111003', '56 Tran Hung Dao, Q1, TP.HCM',         '079201010003', 'VCB',  'Vietcombank', NULL),
  -- member_id=5: PC2
  (5,  NULL, 'Tran Minh Duc',      '0901111004', '78 Dinh Tien Hoang, BT, TP.HCM',       '079201010004', 'ACB',  'ACB',         NULL),
  -- member_id=6: TL Drone
  (6,  1,    'Le Anh Khoa',        '0901111001', '12 Nguyen Van Cu, Q5, TP.HCM',         '079201010001', 'VCB',  'Vietcombank', NULL),
  -- member_id=7: TL ArmBot
  (7,  2,    'Pham Thi Ngoc',      '0901111002', '34 Ly Thuong Kiet, Q10, TP.HCM',       '079201010002', 'TCB',  'Techcombank', NULL),
  -- member_id=8..11: Teacher Drone 1-4
  (8,  1,    'Vu Hoang Long',      '0901111005', '90 Cach Mang Thang 8, Q3, TP.HCM',     '079201010005', 'MB',   'MB Bank',     '8201110001'),
  (9,  1,    'Dang Thi Mai',       '0901111006', '11 Hoang Dieu, Q4, TP.HCM',            '079201010006', 'BIDV', 'BIDV',        '8201110002'),
  (10, 1,    'Bui Van Hung',       '0901111007', '22 Phan Dang Luu, BT, TP.HCM',         '079201010007', 'VCB',  'Vietcombank', '8201110003'),
  (11, 1,    'Ngo Thi Lan',        '0901111008', '33 Truong Chinh, Tan Binh, TP.HCM',     '079201010008', 'TCB',  'Techcombank', '8201110004'),
  -- member_id=12..15: Teacher ArmBot 1-4
  (12, 2,    'Trinh Van Nam',      '0901111009', '44 Le Van Sy, Q3, TP.HCM',             '079201010009', 'ACB',  'ACB',         '8201110005'),
  (13, 2,    'Hoang Thi Yen',      '0901111010', '55 Nguyen Dinh Chieu, Q3, TP.HCM',     '079201010010', 'VCB',  'Vietcombank', '8201110006'),
  (14, 2,    'Ly Minh Tuan',       '0901111011', '66 Vo Van Tan, Q3, TP.HCM',            '079201010011', 'MB',   'MB Bank',     '8201110007'),
  (15, 2,    'Cao Thi Diem',       '0901111012', '77 No Trang Long, BT, TP.HCM',         '079201010012', 'TCB',  'Techcombank', '8201110008'),
  -- member_id=16..20: TA Drone 1-5
  (16, 1,    'Phan Van An',        '0901111013', '88 Dinh Bo Linh, BT, TP.HCM',          '079201010013', 'VCB',  'Vietcombank', NULL),
  (17, 1,    'Dinh Thi Bich',      '0901111014', '99 Bach Dang, Binh Thanh, TP.HCM',     '079201010014', 'ACB',  'ACB',         NULL),
  (18, 1,    'To Minh Cuong',      '0901111015', '10 Xo Viet Nghe Tinh, BT, TP.HCM',     '079201010015', 'BIDV', 'BIDV',        NULL),
  (19, 1,    'Nguyen Thi Dung',    '0901111016', '21 Phan Van Tri, GV, TP.HCM',          '079201010016', 'VCB',  'Vietcombank', NULL),
  (20, 1,    'Luu Van Em',         '0901111017', '32 Le Quang Dinh, BT, TP.HCM',         '079201010017', 'TCB',  'Techcombank', NULL),
  -- member_id=21..25: TA ArmBot 1-5
  (21, 2,    'Mai Thi Phuong',     '0901111018', '43 Nguyen Xi, BT, TP.HCM',             '079201010018', 'MB',   'MB Bank',     NULL),
  (22, 2,    'Duong Van Quan',     '0901111019', '54 Bui Dinh Tuy, BT, TP.HCM',          '079201010019', 'VCB',  'Vietcombank', NULL),
  (23, 2,    'Huynh Thi Ry',       '0901111020', '65 Chu Van An, BT, TP.HCM',            '079201010020', 'ACB',  'ACB',         NULL),
  (24, 2,    'Tran Van Son',       '0901111021', '76 Ung Van Khiem, BT, TP.HCM',         '079201010021', 'TCB',  'Techcombank', NULL),
  (25, 2,    'Vo Thi Tam',         '0901111022', '87 Pham Van Dong, GV, TP.HCM',         '079201010022', 'VCB',  'Vietcombank', NULL);

-- Set team leaders
UPDATE teams SET leader_member_id = 6 WHERE team_id = 1;  -- TL Drone = member_id=6
UPDATE teams SET leader_member_id = 7 WHERE team_id = 2;  -- TL ArmBot = member_id=7


-- =========================
-- E) TOPICS
-- =========================
INSERT INTO topics (topic_name, description, is_active) VALUES
  ('Drone & UAV',          'Thiet ke, lap trinh va van hanh may bay khong nguoi lai',              true),
  ('Lap trinh Drone',      'Mission Planner, ArduPilot, Tello SDK, bay tu dong',                   true),
  ('An toan bay',          'Quy trinh an toan, quy dinh phap luat UAV tai Viet Nam',               true),
  ('Canh tay Robot',       'Lap trinh va dieu khien canh tay robot cong nghiep va giao duc',       true),
  ('Dong hoc Robot',       'Forward/Inverse Kinematics, quy dao chuyen dong canh tay robot',       true),
  ('Lap trinh ROS',        'Robot Operating System: nodes, topics, services, URDF',                true),
  ('Dien tu & Nhung',      'Vi dieu khien, PWM, giao tiep UART/I2C/SPI cho robot',                true),
  ('Xu ly hinh anh',       'Computer Vision, OpenCV ung dung trong robot va drone',                true),
  ('Lap trinh Python',     'Python nen tang cho dieu khien robot, xu ly du lieu sensor',           true),
  ('Thiet ke 3D',          'Fusion 360, thiet ke phu kien drone va linh kien canh tay robot',      true);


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
  -- member_id=6: Le Anh Khoa (TL Drone)
  (6,  4,  true), (6,  5,  true), (6,  6,  true), (6,  13, true), (6,  14, true),
  -- member_id=7: Pham Thi Ngoc (TL ArmBot)
  (7,  7,  true), (7,  8,  true), (7,  3,  true), (7,  13, true), (7,  14, true),
  -- member_id=8..11: Teachers Drone
  (8,  1,  true), (8,  4,  true), (8,  9,  true), (8,  15, true),
  (9,  5,  true), (9,  6,  true), (9,  12, true), (9,  15, true),
  (10, 1,  true), (10, 9,  true), (10, 11, true), (10, 13, true),
  (11, 2,  true), (11, 10, true), (11, 15, true),
  -- member_id=12..15: Teachers ArmBot
  (12, 1,  true), (12, 7,  true), (12, 8,  true), (12, 13, true),
  (13, 3,  true), (13, 7,  true), (13, 9,  true), (13, 14, true),
  (14, 1,  true), (14, 2,  true), (14, 8,  true), (14, 15, true),
  (15, 3,  true), (15, 11, true), (15, 13, true),
  -- member_id=16..20: TAs Drone
  (16, 4,  true), (16, 6,  true), (16, 15, true),
  (17, 1,  true), (17, 4,  true), (17, 14, true),
  (18, 5,  true), (18, 12, true), (18, 15, true),
  (19, 6,  true), (19, 9,  true), (19, 14, true),
  (20, 2,  true), (20, 10, true), (20, 15, true),
  -- member_id=21..25: TAs ArmBot
  (21, 8,  true), (21, 1,  true), (21, 15, true),
  (22, 7,  true), (22, 2,  true), (22, 14, true),
  (23, 3,  true), (23, 9,  true), (23, 15, true),
  (24, 8,  true), (24, 11, true), (24, 14, true),
  (25, 1,  true), (25, 3,  true), (25, 15, true);


-- =========================
-- H) TEAM_TOPICS
-- =========================
INSERT INTO team_topics (team_id, topic_id, is_active) VALUES
  (1, 1, true), (1, 2, true), (1, 3, true), (1, 8, true), (1, 9, true),
  (2, 4, true), (2, 5, true), (2, 6, true), (2, 7, true), (2, 8, true);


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
  ('SUB-D01', 'Co ban ve Drone',             true, 'Nguyen ly bay, cau tao drone, quy dinh bay tai Viet Nam.',                      1),
  ('SUB-D02', 'Thuc hanh bay an toan',       true, 'Bay thu indoor co luoi bao ve, quy trinh khoi dong va ha canh.',                3),
  ('SUB-D03', 'Lap trinh Drone Tello SDK',   true, 'Python + Tello SDK: takeoff/land, bay theo toa do, vong lap.',                  2),
  ('SUB-D04', 'Mission Planner & Waypoints', true, 'ArduPilot, thiet lap waypoint, failsafe, giam sat telemetry.',                  2),
  ('SUB-D05', 'Drone va Computer Vision',    true, 'OpenCV + drone: nhan dien vat the, tracking mau sac, landing tu dong.',         8),
  ('SUB-A01', 'Gioi thieu Canh Tay Robot',   true, 'Cau truc DOF, cac loai khop, ung dung cong nghiep va giao duc.',                4),
  ('SUB-A02', 'Kinematics Co Ban',           true, 'Forward kinematics, Denavit-Hartenberg, tinh toan tu the end-effector.',         5),
  ('SUB-A03', 'Lap trinh Dobot Magician',    true, 'Dobot SDK Python, pick-and-place co ban, teaching mode.',                        4),
  ('SUB-A04', 'ROS cho Canh Tay Robot',      true, 'ROS nodes, MoveIt! planning, dieu khien canh tay qua ROS topics.',               6),
  ('SUB-A05', 'Computer Vision cho Robot',   true, 'OpenCV nhan dien vat the, tich hop camera voi canh tay robot.',                  8);


-- =========================
-- K) COURSE_SUBJECTS
-- =========================
INSERT INTO course_subjects (course_id, subject_id, is_active) VALUES
  (1, 1, true), (1, 2, true),
  (2, 3, true), (2, 4, true), (2, 5, true),
  (3, 6, true), (3, 7, true), (3, 8, true),
  (4, 8, true), (4, 9, true), (4, 10, true),
  (5, 1, true), (5, 3, true), (5, 6, true), (5, 8, true);


-- =========================
-- L) SUBJECT_SKILLS
-- =========================
INSERT INTO subject_skills (subject_id, skill_id, is_active) VALUES
  (1,  15, true), (1,  6,  true),
  (2,  6,  true), (2,  15, true),
  (3,  4,  true), (3,  1,  true),
  (4,  5,  true), (4,  1,  true),
  (5,  9,  true), (5,  4,  true),
  (6,  7,  true), (6,  13, true),
  (7,  7,  true), (7,  1,  true),
  (8,  8,  true), (8,  1,  true),
  (9,  3,  true), (9,  8,  true),
  (10, 9,  true), (10, 8,  true);


-- =========================
-- M) EVENTS
-- =========================
INSERT INTO events (event_code, event_name, is_active, description) VALUES
  ('EVT-DRONECON-2026', 'Drone Racing & Show 2026',  true, 'Cuoc thi drone racing va bieu dien doi hinh cho hoc sinh THPT toan TP.HCM.'),
  ('EVT-ARMBOT-2026',   'Robot Arm Challenge 2026',  true, 'Cuoc thi lap trinh canh tay robot: pick-and-place chinh xac nhat.'),
  ('EVT-STEMFEST-2026', 'STEM Festival 2026',        true, 'Le hoi STEM cuoi nam: trien lam drone va robot, trao giai sang tao.');


-- =========================
-- N) SUBJECT_SESSIONS
-- =========================
INSERT INTO subject_sessions (title, description, subject_id, duration, session_no) VALUES
  ('Drone CB - B1: Ly thuyet & Quy dinh',    'Nguyen ly bay, cau tao drone, quy dinh phap luat UAV tai VN',        1, '2 hours', 1),
  ('Drone CB - B2: Nhan biet linh kien',      'Thao lap, nhan biet ESC, motor, canh quat, pin LiPo',                1, '2 hours', 2),
  ('Bay An Toan - B1: Khoi dong & Ha canh',  'Quy trinh preflight check, takeoff/landing trong san luoi',           2, '2 hours', 1),
  ('Bay An Toan - B2: Bay dieu khien tay',   'Dieu khien RC: hover, di chuyen 4 huong, xoay yaw',                   2, '2 hours', 2),
  ('Bay An Toan - B3: Mini thu thach',        'Bay qua chuong ngai vat trong san, mini competition',                 2, '2 hours', 3),
  ('Tello SDK - B1: Ket noi & Lenh co ban',  'Cai moi truong Python, ket noi WiFi Tello, takeoff/land/flip',        3, '2 hours', 1),
  ('Tello SDK - B2: Bay theo toa do',         'Lenh move_forward, rotate_cw, fly hinh vuong/tam giac',              3, '2 hours', 2),
  ('Tello SDK - B3: Du an bay tu dong',       'Hoc sinh lap trinh drone bay theo lo trinh tu chon',                  3, '2 hours', 3),
  ('ArmBot - B1: Gioi thieu DOF',            'Cac loai khop, DOF, ung dung thuc te trong cong nghiep',              6, '2 hours', 1),
  ('ArmBot - B2: Demo & Thao lap',           'Thao lap Dobot Magician, nhan biet cac bo phan',                      6, '2 hours', 2),
  ('Dobot SDK - B1: Teaching Mode',          'Cai SDK, ket noi Dobot, day vi tri bang teaching mode',               8, '2 hours', 1),
  ('Dobot SDK - B2: Pick-and-Place',         'Lap trinh Python gap vat tu vi tri A den B, loop tu dong',             8, '2 hours', 2),
  ('Dobot SDK - B3: Du an sort vat',         'Hoc sinh thiet ke bai toan sap xep vat theo mau sac',                 8, '2 hours', 3);


-- =========================
-- O) EVENT_SESSIONS
-- =========================
INSERT INTO event_sessions (title, description, event_id, duration, session_no) VALUES
  ('Drone Con - Khai mac',              'Gioi thieu luat thi dua drone racing, check-in doi thi',              1, '1 hour',  1),
  ('Drone Con - Vong loai',             'Cac doi dua drone qua cong, tinh gio vong loai',                     1, '3 hours', 2),
  ('Drone Con - Chung ket & Trao giai', 'Top 6 chung ket, bieu dien doi hinh drone show, trao giai',          1, '2 hours', 3),
  ('Robot Arm - Khai mac',              'Gioi thieu luat thi: gap vat theo mau, thoi gian, chinh xac',        2, '1 hour',  1),
  ('Robot Arm - Vong loai',             'Cac doi lap trinh canh tay robot hoan thanh thu thach gap vat',       2, '3 hours', 2),
  ('Robot Arm - Chung ket & Trao giai', 'Top 6 chung ket, trao giai nhat nhi ba va giai sang tao',             2, '2 hours', 3),
  ('STEM Fest - Trien lam Drone',       'Hoc sinh trung bay du an drone, demo bay tu dong',                   3, '2 hours', 1),
  ('STEM Fest - Trien lam Robot Arm',   'Hoc sinh trung bay canh tay robot, demo pick-and-place thong minh',  3, '2 hours', 2);


-- =========================
-- P) EVENT_SESSION_TOPICS & SKILLS
-- =========================
INSERT INTO event_session_topics (event_session_id, topic_id, is_active) VALUES
  (1, 1, true), (2, 1, true), (2, 2, true), (3, 1, true),
  (4, 4, true), (5, 4, true), (5, 6, true), (6, 4, true),
  (7, 1, true), (7, 2, true), (8, 4, true), (8, 6, true);

INSERT INTO event_session_skills (event_session_id, skill_id, is_active) VALUES
  (2, 6, true), (2, 4, true),
  (3, 6, true), (3, 15, true),
  (5, 8, true), (5, 1, true),
  (6, 8, true), (6, 13, true),
  (7, 4, true), (7, 9, true),
  (8, 8, true), (8, 9, true);


-- =========================
-- Q) CATEGORIES & EQUIPMENT
-- equipment status: 1=AVAILABLE, 2=BORROWED, 3=DAMAGED, 4=LOST, 5=UNAVAILABLE
-- =========================
INSERT INTO categories (category_name, description) VALUES
  ('Drone & UAV',          'May bay khong nguoi lai phuc vu khoa hoc va su kien'),
  ('Canh tay Robot',       'Canh tay robot cong nghiep va giao duc'),
  ('Thiet bi Dien tu',     'Arduino, Raspberry Pi, cam bien va linh kien dien tu'),
  ('Phu kien Drone',       'Pin LiPo, canh quat, ESC, sac drone'),
  ('Thiet bi Trinh chieu', 'Man hinh, may chieu, smart TV cho phong hoc STEM');

INSERT INTO equipment (category_id, sponsored_by, equipment_name, equipment_code, handover_minute, status, description, img_link) VALUES
  -- category 1: Drone
  (1, 'DJI Vietnam',      'DJI Tello EDU #1',           'EQ-TELLO-001', '10', 1, 'Drone DJI Tello EDU lap trinh Python SDK',           NULL),
  (1, 'DJI Vietnam',      'DJI Tello EDU #2',           'EQ-TELLO-002', '10', 1, 'Drone DJI Tello EDU - chiec so 2',                   NULL),
  (1, 'DJI Vietnam',      'DJI Tello EDU #3',           'EQ-TELLO-003', '10', 1, 'Drone DJI Tello EDU - chiec so 3',                   NULL),
  (1, 'DJI Vietnam',      'DJI Tello EDU #4',           'EQ-TELLO-004', '10', 1, 'Drone DJI Tello EDU - chiec so 4',                   NULL),
  (1, 'FSTEM Foundation', 'Drone dua Eachine E010 #1',  'EQ-RACE-001',  '10', 1, 'Drone dua mini cho hoc sinh moi hoc dieu khien tay', NULL),
  (1, 'FSTEM Foundation', 'Drone dua Eachine E010 #2',  'EQ-RACE-002',  '10', 5, 'Dang bao tri canh quat',                             NULL),
  (1, 'FSTEM Foundation', 'Drone dua Eachine E010 #3',  'EQ-RACE-003',  '10', 1, 'Drone dua mini - chiec so 3',                        NULL),
  -- category 2: Robot Arm
  (2, 'ABB Vietnam',      'Dobot Magician #1',           'EQ-DOBOT-001', '30', 1, 'Dobot Magician 4DOF, chinh xac 0.2mm',              NULL),
  (2, 'ABB Vietnam',      'Dobot Magician #2',           'EQ-DOBOT-002', '30', 1, 'Dobot Magician - chiec so 2',                       NULL),
  (2, 'ABB Vietnam',      'Dobot Magician #3',           'EQ-DOBOT-003', '30', 2, 'Dang cho muon - su kien Robot Arm',                 NULL),
  (2, 'ABB Vietnam',      'uArm Swift Pro #1',           'EQ-UARM-001',  '30', 1, 'Canh tay robot 4DOF uArm Swift Pro',                NULL),
  (2, 'ABB Vietnam',      'uArm Swift Pro #2',           'EQ-UARM-002',  '30', 1, 'uArm Swift Pro - chiec so 2',                       NULL),
  -- category 3: Electronics
  (3, 'FSTEM Foundation', 'Raspberry Pi 4B 8GB #1',      'EQ-RPI-001',   '15', 1, 'Raspberry Pi 4B 8GB, SD 64GB, case tan nhiet',     NULL),
  (3, 'FSTEM Foundation', 'Raspberry Pi 4B 8GB #2',      'EQ-RPI-002',   '15', 4, 'Da bao cao mat - qua han tra',                     NULL),
  (3, 'FSTEM Foundation', 'Arduino Kit #1',               'EQ-ARD-001',   '10', 1, 'Arduino UNO R3 + cam bien 37 mon + breadboard',   NULL),
  -- category 4: Drone accessories
  (4, 'DJI Vietnam',      'Pin LiPo Tello 1100mAh #1',   'EQ-BAT-001',   '5',  1, 'Pin du phong cho DJI Tello EDU',                   NULL),
  (4, 'DJI Vietnam',      'Pin LiPo Tello 1100mAh #2',   'EQ-BAT-002',   '5',  1, 'Pin du phong Tello - chiec so 2',                  NULL),
  (4, 'DJI Vietnam',      'Sac da nang Tello (4 cong)',   'EQ-CHG-001',   '5',  1, 'Sac 4 pin Tello dong thoi',                        NULL),
  -- category 5: Display
  (5, 'Samsung Vietnam',  'Smart TV Samsung 65in #1',    'EQ-TV-001',    '10', 1, 'Smart TV 65 inch 4K phong hoc STEM A',              NULL),
  (5, 'Samsung Vietnam',  'Smart TV Samsung 65in #2',    'EQ-TV-002',    '10', 1, 'Smart TV 65 inch 4K phong hoc STEM B',              NULL);

-- equipment_id mapping:
-- 1=Tello#1, 2=Tello#2, 3=Tello#3, 4=Tello#4
-- 5=Race#1, 6=Race#2(unavail), 7=Race#3
-- 8=Dobot#1, 9=Dobot#2, 10=Dobot#3(borrowed), 11=uArm#1, 12=uArm#2
-- 13=RPi#1, 14=RPi#2(lost), 15=Arduino#1
-- 16=Bat#1, 17=Bat#2, 18=Charger
-- 19=TV#1, 20=TV#2


-- =========================================================
-- R) REQUESTS
-- =========================================================
-- member_id mapping:
--   Manager=1, EquipMgr1=2, EquipMgr2=3, PC1=4, PC2=5
--   TL Drone=6, TL ArmBot=7
--   Teacher Drone: 8,9,10,11 | TA Drone: 16,17,18,19,20
--   Teacher ArmBot: 12,13,14,15 | TA ArmBot: 21,22,23,24,25
--
-- REQ-001 (request_id=1): COMPLETED - Drone CB, PC1, sessions all completed
-- REQ-002 (request_id=2): CANCELLED - ArmBot CB, PC2, manager cancel sau Published
-- REQ-003 (request_id=3): PUBLISHED  - Drone SDK, PC1, all sessions Assigned, 1 session 2 team
-- REQ-004 (request_id=4): ASSIGNING  - ArmBot NC, PC2, 1 session AssignmentRejected
-- REQ-005 (request_id=5): PENDING    - STEM Camp, PC1, bị Reject 2 lần → PC sửa → Pending
-- REQ-006 (request_id=6): PENDING    - Event Drone, PC1, vừa tạo
-- =========================================================
INSERT INTO requests (
  program_coordinator_id, subject_id, course_id, event_id,
  start_date, sessions_required, request_code, request_name,
  customer_name, note, reason, status,
  approved_at, approved_by_member_id,
  created_at, updated_at
) VALUES
  -- REQ-001: COMPLETED - Drone CB tại THPT Le Quy Don (3 sessions, all done)
  (4, NULL, 1, NULL,
   '2026-03-06', 3,
   'REQ-2026-001', 'Drone Co Ban - THPT Le Quy Don', 'THPT Le Quy Don Q3',
   'Hoc sinh lop 10-11, chua co kinh nghiem fly drone.',
   NULL, 6,
   '2026-03-02 09:00:00', 1,
   '2026-02-28 10:00:00', '2026-03-12 11:00:00'),

  -- REQ-002: CANCELLED - ArmBot CB, PC2 tạo, manager cancel sau Published
  (5, NULL, 3, NULL,
   '2026-03-09', 2,
   'REQ-2026-002', 'ArmBot Co Ban - THPT Tran Dai Nghia', 'THPT Tran Dai Nghia',
   'Lop chuyen ly, muon hoc robot arm va kinematics.',
   'Manager huy do truong yeu cau doi lich sang thang 4.', 7,
   '2026-03-05 10:00:00', 1,
   '2026-03-03 09:00:00', '2026-03-14 15:00:00'),

  -- REQ-003: PUBLISHED - Drone SDK, PC1, 3 sessions all Assigned (1 session có 2 team)
  (4, NULL, 2, NULL,
   '2026-03-21', 3,
   'REQ-2026-003', 'Drone Lap Trinh - THPT Nguyen Thi Minh Khai', 'THPT Nguyen Thi Minh Khai',
   'Hoc sinh chuyen Toan-Tin, da biet Python co ban.',
   NULL, 5,
   '2026-03-12 09:00:00', 1,
   '2026-03-10 14:00:00', '2026-03-18 09:00:00'),

  -- REQ-004: ASSIGNING - ArmBot NC, PC2, sessions mix Assigning/AssignmentRejected
  (5, NULL, 4, NULL,
   '2026-03-25', 2,
   'REQ-2026-004', 'ArmBot Nang Cao - THPT Gia Dinh', 'THPT Gia Dinh',
   'Hoc sinh da hoc khoa co ban, muon len ROS va CV.',
   NULL, 4,
   '2026-03-15 14:00:00', 1,
   '2026-03-13 10:00:00', '2026-03-19 10:00:00'),

  -- REQ-005: PENDING (bị Reject Lần 1+2, PC sửa lại, đang chờ duyệt lại)
  (4, NULL, 5, NULL,
   '2026-04-07', 3,
   'REQ-2026-005', 'STEM Summer Camp 2026', 'Truong Quoc Te BIS',
   '40 hoc sinh, 5 ngay trai nghiem drone + robot arm.',
   E'Lần 1: Thoi gian to chuc trung voi lich noi bo FSTEM ngay 07/04/2026. Vui long doi sang tuan sau.\nLần 2: So luong TA yeu cau (5 nguoi) vuot qua kha nang cung ung hien tai. Vui long giam xuong con 3 nguoi.',
   1,
   NULL, NULL,
   '2026-03-01 09:00:00', '2026-03-20 10:00:00'),

  -- REQ-006: PENDING - Event Drone, PC1, vừa tạo
  (4, NULL, NULL, 1,
   '2026-04-15', 1,
   'REQ-2026-006', 'Drone Racing & Show 2026', 'FSTEM Internal Event',
   'To chuc thi drone racing noi bo thang 4/2026.',
   NULL, 1,
   NULL, NULL,
   '2026-03-19 14:00:00', '2026-03-19 14:00:00');


-- =========================================================
-- S) SESSIONS (reservation_id = NULL lúc insert, sẽ UPDATE sau khi có reservations)
-- session status: 1=PENDING, 2=APPROVED, 3=REJECTED, 4=ASSIGNING,
--                 5=ASSIGNMENT_REJECTED, 6=ASSIGNED, 7=CANCELLED, 8=ONGOING, 9=COMPLETED
-- =========================================================
INSERT INTO sessions (
  request_id, session_no, start_at, end_at,
  notes, status,
  subject_session_id, event_session_id,
  teachers_required, tas_required,
  location, is_online,
  created_at, updated_at
) VALUES
  -- REQ-001: 3 sessions COMPLETED (session_id=1,2,3)
  (1, 1, '2026-03-06 08:00:00', '2026-03-06 10:00:00',
   'Buoi khai giang, gioi thieu drone', 9,
   1, NULL, 1, 1, 'THPT Le Quy Don - Phong STEM 101', false,
   '2026-02-28 10:00:00', '2026-03-06 10:05:00'),

  (1, 2, '2026-03-09 08:00:00', '2026-03-09 10:00:00',
   'Nhan biet linh kien, thao lap drone', 9,
   2, NULL, 1, 1, 'THPT Le Quy Don - Phong STEM 101', false,
   '2026-02-28 10:00:00', '2026-03-09 10:05:00'),

  (1, 3, '2026-03-12 08:00:00', '2026-03-12 10:00:00',
   'Preflight check, bay an toan trong nha', 9,
   3, NULL, 1, 1, 'THPT Le Quy Don - San the duc', false,
   '2026-02-28 10:00:00', '2026-03-12 10:05:00'),

  -- REQ-002: 2 sessions CANCELLED (session_id=4,5)
  (2, 1, '2026-03-09 08:00:00', '2026-03-09 10:00:00',
   'Gioi thieu canh tay robot, DOF', 7,
   9, NULL, 1, 1, 'THPT Tran Dai Nghia - Phong Ly thuyet', false,
   '2026-03-03 09:00:00', '2026-03-14 15:00:00'),

  (2, 2, '2026-03-12 08:00:00', '2026-03-12 10:00:00',
   'Thao lap Dobot, nhan biet bo phan', 7,
   10, NULL, 1, 1, 'THPT Tran Dai Nghia - Phong Ly thuyet', false,
   '2026-03-03 09:00:00', '2026-03-14 15:00:00'),

  -- REQ-003: 3 sessions ASSIGNED (session_id=6,7,8)
  (3, 1, '2026-03-21 13:30:00', '2026-03-21 15:30:00',
   'Ket noi Tello SDK, lenh co ban', 6,
   6, NULL, 1, 1, 'THPT Nguyen Thi Minh Khai - Lab 203', false,
   '2026-03-10 14:00:00', '2026-03-18 09:00:00'),

  (3, 2, '2026-03-24 13:30:00', '2026-03-24 15:30:00',
   'Bay theo toa do, lap trinh vong lap', 6,
   7, NULL, 1, 1, 'THPT Nguyen Thi Minh Khai - Lab 203', false,
   '2026-03-10 14:00:00', '2026-03-18 09:00:00'),

  -- session_id=8: 2 teachers + 2 TAs (2 TEAM)
  (3, 3, '2026-03-27 13:30:00', '2026-03-27 15:30:00',
   'Du an drone tu dong - bai thi cuoi khoa', 6,
   8, NULL, 2, 2, 'THPT Nguyen Thi Minh Khai - Lab 203', false,
   '2026-03-10 14:00:00', '2026-03-18 09:00:00'),

  -- REQ-004: session_id=9 ASSIGNING, session_id=10 ASSIGNMENT_REJECTED
  (4, 1, '2026-03-25 08:00:00', '2026-03-25 10:00:00',
   'Dobot pick-and-place Python SDK', 4,
   11, NULL, 1, 1, 'THPT Gia Dinh - Phong Thuc hanh', false,
   '2026-03-13 10:00:00', '2026-03-19 10:00:00'),

  (4, 2, '2026-03-28 08:00:00', '2026-03-28 10:00:00',
   'ROS nodes, topic pub/sub cho arm', 5,
   12, NULL, 1, 1, 'THPT Gia Dinh - Phong Thuc hanh', false,
   '2026-03-13 10:00:00', '2026-03-19 10:00:00'),

  -- REQ-005: 3 sessions PENDING (session_id=11,12,13)
  (5, 1, '2026-04-07 08:00:00', '2026-04-07 10:00:00',
   'Drone CB + ArmBot intro cho STEM Camp', 1,
   1, NULL, 1, 2, 'Truong Quoc Te BIS - Hall A', false,
   '2026-03-01 09:00:00', '2026-03-20 10:00:00'),

  (5, 2, '2026-04-08 08:00:00', '2026-04-08 10:00:00',
   'Lap trinh Tello SDK co ban', 1,
   6, NULL, 1, 2, 'Truong Quoc Te BIS - Lab 1', false,
   '2026-03-01 09:00:00', '2026-03-20 10:00:00'),

  (5, 3, '2026-04-09 08:00:00', '2026-04-09 10:00:00',
   'Robot Arm pick-and-place demo', 1,
   11, NULL, 1, 2, 'Truong Quoc Te BIS - Lab 2', false,
   '2026-03-01 09:00:00', '2026-03-20 10:00:00'),

  -- REQ-006: 1 session PENDING (session_id=14)
  (6, 1, '2026-04-15 07:00:00', '2026-04-15 18:00:00',
   'Thi drone racing & show ca ngay', 1,
   NULL, 1, 2, 2, 'FSTEM HQ - San ngoai troi', false,
   '2026-03-19 14:00:00', '2026-03-19 14:00:00');


-- =========================================================
-- T) TEAM_SESSIONS
-- =========================================================
-- REQ-001 (session 1,2,3): Team Drone (team_id=1)
-- REQ-002 (session 4,5): Team ArmBot (team_id=2) - dù cancelled vẫn có record
-- REQ-003 session 6,7: Team Drone only
-- REQ-003 session 8: BOTH teams (2 team cùng phụ trách)
--   Team Drone: 1T + 1TA; Team ArmBot: 1T + 1TA
-- REQ-004 session 9,10: Team ArmBot
INSERT INTO team_sessions (team_id, session_id, teachers_required, tas_required) VALUES
  -- REQ-001
  (1, 1, 1, 1),
  (1, 2, 1, 1),
  (1, 3, 1, 1),
  -- REQ-002
  (2, 4, 1, 1),
  (2, 5, 1, 1),
  -- REQ-003 session 6,7: Team Drone
  (1, 6, 1, 1),
  (1, 7, 1, 1),
  -- REQ-003 session 8: BOTH teams
  (1, 8, 1, 1),
  (2, 8, 1, 1),
  -- REQ-004
  (2, 9,  1, 1),
  (2, 10, 1, 1);


-- =========================================================
-- U) RESERVATIONS
-- created_by_member_id = Manager (member_id=1)
-- Mỗi session Approved trở lên sẽ có reservation
-- =========================================================
-- reservation_id=1: REQ-001 session 1
-- reservation_id=2: REQ-001 session 2
-- reservation_id=3: REQ-001 session 3
-- reservation_id=4: REQ-003 session 6
-- reservation_id=5: REQ-003 session 7
-- reservation_id=6: REQ-003 session 8
INSERT INTO reservations (created_by_member_id, start_at, end_at, created_at) VALUES
  (1, '2026-03-06 07:30:00', '2026-03-06 10:30:00', '2026-03-02 09:30:00'),  -- id=1, REQ001 S1
  (1, '2026-03-09 07:30:00', '2026-03-09 10:30:00', '2026-03-02 09:35:00'),  -- id=2, REQ001 S2
  (1, '2026-03-12 07:30:00', '2026-03-12 10:30:00', '2026-03-02 09:40:00'),  -- id=3, REQ001 S3
  (1, '2026-03-21 13:00:00', '2026-03-21 16:00:00', '2026-03-12 09:30:00'),  -- id=4, REQ003 S6
  (1, '2026-03-24 13:00:00', '2026-03-24 16:00:00', '2026-03-12 09:35:00'),  -- id=5, REQ003 S7
  (1, '2026-03-27 13:00:00', '2026-03-27 16:00:00', '2026-03-12 09:40:00');  -- id=6, REQ003 S8

-- Equipment reservations (đảm bảo không trùng lịch)
INSERT INTO equipment_reservations (reservation_id, equipment_id, is_temporarily_cancelled) VALUES
  -- REQ001 S1: Tello#1, Tello#2
  (1, 1, false), (1, 2, false),
  -- REQ001 S2: Tello#1, Tello#2
  (2, 1, false), (2, 2, false),
  -- REQ001 S3: Tello#1 (bay ngoài trời)
  (3, 1, false),
  -- REQ003 S6: Tello#1, Tello#2
  (4, 1, false), (4, 2, false),
  -- REQ003 S7: Tello#1, Tello#2
  (5, 1, false), (5, 2, false),
  -- REQ003 S8: Tello#1, Tello#2, Dobot#1 (cả 2 team dùng)
  (6, 1, false), (6, 2, false), (6, 8, false);

-- Update sessions với reservation_id (đã INSERT inline ở trên, cập nhật qua UPDATE)
-- Gắn reservation_id vào sessions sau khi reservations đã insert
UPDATE sessions SET reservation_id = 1 WHERE session_id = 1;
UPDATE sessions SET reservation_id = 2 WHERE session_id = 2;
UPDATE sessions SET reservation_id = 3 WHERE session_id = 3;
UPDATE sessions SET reservation_id = 4 WHERE session_id = 6;
UPDATE sessions SET reservation_id = 5 WHERE session_id = 7;
UPDATE sessions SET reservation_id = 6 WHERE session_id = 8;


-- =========================================================
-- V) ASSIGNMENTS
-- =========================================================
-- assignment status: 1=PENDING, 2=APPROVED, 3=REJECTED, 4=CANCELLED
--
-- REQ-001 sessions 1,2,3: COMPLETED → assignments đã APPROVED
--   S1,S2,S3: Teacher=Vu Hoang Long(8), TA=Phan Van An(16) [TL Drone=6]
--
-- REQ-002 sessions 4,5: CANCELLED → assignments đã được tạo và APPROVED
--   S4,S5: Teacher=Trinh Van Nam(12), TA=Mai Thi Phuong(21) [TL ArmBot=7]
--   (dù session cancelled, assignment record vẫn còn với status Approved)
--
-- REQ-003 session 6: ASSIGNED → assignments APPROVED
--   Teacher=Vu Hoang Long(8), TA=Phan Van An(16) [TL Drone=6]
-- REQ-003 session 7: ASSIGNED → assignments APPROVED
--   Teacher=Dang Thi Mai(9), TA=Dinh Thi Bich(17) [TL Drone=6]
-- REQ-003 session 8: ASSIGNED → 2 team
--   Team Drone: Teacher=Bui Van Hung(10), TA=To Minh Cuong(18) [assigned_by TL Drone=6]
--   Team ArmBot: Teacher=Hoang Thi Yen(13), TA=Duong Van Quan(22) [assigned_by TL ArmBot=7]
--
-- REQ-004 session 9: ASSIGNING → assignments PENDING (TL phân rồi, chờ manager duyệt)
--   Teacher=Ly Minh Tuan(14), TA=Huynh Thi Ry(23) [TL ArmBot=7]
-- REQ-004 session 10: ASSIGNMENT_REJECTED → 1 assignment REJECTED (TA bị reject)
--   Teacher=Cao Thi Diem(15) - PENDING (chờ duyệt lại sau khi TL sửa)
--   TA=Tran Van Son(24) - REJECTED (manager reject)
--   TL cần đổi TA mới → assignment TA đổi member → status về PENDING
--   (Simulated: TA đã được TL đổi sang Vo Thi Tam=25, status=PENDING)
-- =========================================================

INSERT INTO assignments (
  session_id, staff_member_id, staff_role, status,
  assigned_by_member_id, assigned_at,
  approved_by_member_id, approved_at,
  reason
) VALUES
  -- ===== REQ-001 S1 (session_id=1): COMPLETED - assignments APPROVED =====
  (1, 8,  'teacher', 2, 6, '2026-03-02 10:00:00', 1, '2026-03-03 09:00:00', NULL),
  (1, 16, 'ta',      2, 6, '2026-03-02 10:05:00', 1, '2026-03-03 09:05:00', NULL),

  -- ===== REQ-001 S2 (session_id=2): COMPLETED - assignments APPROVED =====
  (2, 8,  'teacher', 2, 6, '2026-03-02 10:00:00', 1, '2026-03-03 09:00:00', NULL),
  (2, 16, 'ta',      2, 6, '2026-03-02 10:05:00', 1, '2026-03-03 09:05:00', NULL),

  -- ===== REQ-001 S3 (session_id=3): COMPLETED - assignments APPROVED =====
  (3, 8,  'teacher', 2, 6, '2026-03-02 10:00:00', 1, '2026-03-03 09:00:00', NULL),
  (3, 16, 'ta',      2, 6, '2026-03-02 10:05:00', 1, '2026-03-03 09:05:00', NULL),

  -- ===== REQ-002 S4 (session_id=4): CANCELLED - assignments APPROVED trước khi cancel =====
  (4, 12, 'teacher', 2, 7, '2026-03-06 10:00:00', 1, '2026-03-07 09:00:00', NULL),
  (4, 21, 'ta',      2, 7, '2026-03-06 10:05:00', 1, '2026-03-07 09:05:00', NULL),

  -- ===== REQ-002 S5 (session_id=5): CANCELLED - assignments APPROVED trước khi cancel =====
  (5, 12, 'teacher', 2, 7, '2026-03-06 10:00:00', 1, '2026-03-07 09:00:00', NULL),
  (5, 21, 'ta',      2, 7, '2026-03-06 10:05:00', 1, '2026-03-07 09:05:00', NULL),

  -- ===== REQ-003 S6 (session_id=6): ASSIGNED - assignments APPROVED =====
  (6, 8,  'teacher', 2, 6, '2026-03-13 10:00:00', 1, '2026-03-14 09:00:00', NULL),
  (6, 16, 'ta',      2, 6, '2026-03-13 10:05:00', 1, '2026-03-14 09:05:00', NULL),

  -- ===== REQ-003 S7 (session_id=7): ASSIGNED - assignments APPROVED =====
  (7, 9,  'teacher', 2, 6, '2026-03-13 10:00:00', 1, '2026-03-14 09:00:00', NULL),
  (7, 17, 'ta',      2, 6, '2026-03-13 10:05:00', 1, '2026-03-14 09:05:00', NULL),

  -- ===== REQ-003 S8 (session_id=8): ASSIGNED - 2 team =====
  -- Team Drone (assigned_by TL Drone=6)
  (8, 10, 'teacher', 2, 6, '2026-03-13 10:00:00', 1, '2026-03-14 09:00:00', NULL),
  (8, 18, 'ta',      2, 6, '2026-03-13 10:05:00', 1, '2026-03-14 09:05:00', NULL),
  -- Team ArmBot (assigned_by TL ArmBot=7)
  (8, 13, 'teacher', 2, 7, '2026-03-13 11:00:00', 1, '2026-03-14 09:10:00', NULL),
  (8, 22, 'ta',      2, 7, '2026-03-13 11:05:00', 1, '2026-03-14 09:15:00', NULL),

  -- ===== REQ-004 S9 (session_id=9): ASSIGNING - assignments PENDING (TL phân, manager chưa duyệt) =====
  (9, 14, 'teacher', 1, 7, '2026-03-17 10:00:00', NULL, NULL, NULL),
  (9, 23, 'ta',      1, 7, '2026-03-17 10:05:00', NULL, NULL, NULL),

  -- ===== REQ-004 S10 (session_id=10): ASSIGNMENT_REJECTED =====
  -- Teacher: TL phân Cao Thi Diem(15) → manager reject → TL đổi → PENDING với staff mới
  -- Simulate: assignment teacher đã bị reject, TL đã đổi sang Ly Minh Tuan(14) nhưng 14 đã ở S9
  -- Dùng Cao Thi Diem(15) làm teacher PENDING (TL vừa đổi lại)
  (10, 15, 'teacher', 1, 7, '2026-03-19 10:00:00', NULL, NULL, NULL),
  -- TA: Tran Van Son(24) bị manager REJECT, TL cần đổi → dùng Vo Thi Tam(25) - PENDING
  (10, 25, 'ta',      1, 7, '2026-03-19 10:10:00', NULL, NULL,
   E'Lần 1: TA Tran Van Son bi tu choi do lich bi xung dot voi session khac. Vui long chon TA khac.');
  -- Note: assignment cũ của Tran Van Son(24) đã bị REJECTED, TL đã phân lại sang Vo Thi Tam(25)
  -- assignment_id của Tran Van Son sẽ insert sau với status=3 (REJECTED)

-- Insert assignment bị reject (Tran Van Son - session 10)
INSERT INTO assignments (
  session_id, staff_member_id, staff_role, status,
  assigned_by_member_id, assigned_at,
  approved_by_member_id, approved_at,
  reason
) VALUES
  (10, 24, 'ta', 3, 7, '2026-03-17 10:05:00', 1, '2026-03-18 09:00:00',
   'Lần 1: TA Tran Van Son bi tu choi do lich bi xung dot voi session khac. Vui long chon TA khac.');


-- =========================================================
-- W) ATTENDANCE
-- Tạo khi manager approve assignment
-- attendance_by_member_id = TL của team đó
-- checkin/checkout chỉ có khi session đã Ongoing/Completed
-- =========================================================
-- REQ-001: sessions COMPLETED → có checkin + checkout
-- REQ-002: sessions CANCELLED → attendance đã tạo nhưng null checkin (cancel trước khi start)
-- REQ-003: sessions ASSIGNED (chưa diễn ra) → attendance tạo sẵn, checkin/checkout null
INSERT INTO attendance (member_id, session_id, checkin_at, checkout_at, attendance_by_member_id, note) VALUES
  -- REQ-001 S1 (session_id=1): COMPLETED
  (8,  1, '2026-03-06 07:55:00', '2026-03-06 10:05:00', 6, 'Dung gio'),
  (16, 1, '2026-03-06 07:58:00', '2026-03-06 10:02:00', 6, 'Dung gio'),

  -- REQ-001 S2 (session_id=2): COMPLETED
  (8,  2, '2026-03-09 08:00:00', '2026-03-09 10:00:00', 6, NULL),
  (16, 2, '2026-03-09 08:10:00', '2026-03-09 10:00:00', 6, 'Tre 10 phut'),

  -- REQ-001 S3 (session_id=3): COMPLETED
  (8,  3, '2026-03-12 07:57:00', '2026-03-12 10:03:00', 6, NULL),
  (16, 3, '2026-03-12 08:00:00', '2026-03-12 10:00:00', 6, NULL),

  -- REQ-002 S4 (session_id=4): CANCELLED → attendance tạo, không checkin
  (12, 4, NULL, NULL, 7, 'Session bi huy truoc khi dien ra'),
  (21, 4, NULL, NULL, 7, 'Session bi huy truoc khi dien ra'),

  -- REQ-002 S5 (session_id=5): CANCELLED → attendance tạo, không checkin
  (12, 5, NULL, NULL, 7, 'Session bi huy truoc khi dien ra'),
  (21, 5, NULL, NULL, 7, 'Session bi huy truoc khi dien ra'),

  -- REQ-003 S6 (session_id=6): ASSIGNED (chưa diễn ra)
  (8,  6, NULL, NULL, 6, NULL),
  (16, 6, NULL, NULL, 6, NULL),

  -- REQ-003 S7 (session_id=7): ASSIGNED (chưa diễn ra)
  (9,  7, NULL, NULL, 6, NULL),
  (17, 7, NULL, NULL, 6, NULL),

  -- REQ-003 S8 (session_id=8): ASSIGNED - 2 team (chưa diễn ra)
  (10, 8, NULL, NULL, 6, NULL),
  (18, 8, NULL, NULL, 6, NULL),
  (13, 8, NULL, NULL, 7, NULL),
  (22, 8, NULL, NULL, 7, NULL);


-- =========================================================
-- X) BORROWINGS & EQUIPMENT_BORROWINGS
-- borrowing status: 1=BORROWED, 2=PARTIAL_RETURNED, 3=RETURNED, 4=OVERDUE
-- equipment_borrowing status: 1=BORROWED, 2=RETURNED, 3=DAMAGED, 4=LOST
--
-- lent_by_member_id: Equipment Manager (member_id=2 hoặc 3)
-- received_by_member_id: Equipment Manager nhận lại
--
-- Borrowing 1: RETURNED - Teacher Drone 1 (member=8) mượn Tello#3 → đã trả ok
-- Borrowing 2: BORROWED  - Teacher ArmBot 1 (member=12) mượn Dobot#3 → đang mượn
-- Borrowing 3: OVERDUE   - Teacher Drone 3 (member=10) mượn RPi#2 → quá hạn, RPi bị báo mất
-- Borrowing 4: RETURNED  - nhưng 1 item LOST (RPi#2 mất trong borrowing 3)
-- =========================================================
INSERT INTO borrowings (
  status, description, note,
  borrowed_by_member_id, lent_by_member_id,
  returned_due_date, created_at
) VALUES
  -- borrowing_id=1: RETURNED - Tello#3, đã trả đầy đủ
  (3, 'Muon Tello EDU #3 cho thuc hanh khoa Drone CB',
   'Da tra dung han, tinh trang tot',
   8, 2, '2026-03-10 17:00:00', '2026-03-06 07:00:00'),

  -- borrowing_id=2: BORROWED - Dobot#3, đang mượn chưa đến hạn
  (1, 'Muon Dobot Magician #3 cho su kien Robot Arm Challenge',
   'GV Trinh Van Nam muon cho demo su kien',
   12, 2, '2026-03-28 17:00:00', '2026-03-15 09:00:00'),

  -- borrowing_id=3: OVERDUE - RPi#2 quá hạn (hạn 12/03, giờ 20/03 vẫn chưa trả) + bị mất
  (4, 'Muon Raspberry Pi #2 cho du an Computer Vision drone',
   'Qua han 8 ngay. Nguoi muon bao mat thiet bi.',
   10, 3, '2026-03-12 17:00:00', '2026-03-05 14:00:00');

INSERT INTO equipment_borrowings (
  borrowing_id, equipment_id, status,
  checkout_at, checkin_at, received_by_member_id
) VALUES
  -- borrowing 1: Tello#3 đã RETURNED
  (1, 3,  2, '2026-03-06 07:00:00', '2026-03-10 16:30:00', 2),

  -- borrowing 2: Dobot#3 đang BORROWED
  (2, 10, 1, '2026-03-15 09:00:00', NULL, NULL),

  -- borrowing 3: RPi#2 báo LOST (còn đang mượn, quá hạn)
  (3, 14, 4, '2026-03-05 14:00:00', NULL, NULL);

-- Cập nhật equipment status theo borrowing
-- Tello#3 (eq_id=3): đã trả → AVAILABLE (status=1) - đã set sẵn
-- Dobot#3 (eq_id=10): đang mượn → BORROWED (status=2) - đã set sẵn
-- RPi#2 (eq_id=14): báo mất → LOST (status=4) - đã set sẵn


-- =========================================================
-- Y) TASK_REPORTS & WALLETS & TRANSACTIONS & EXPENSES & CONTRIBUTIONS
-- Task report chỉ được tạo khi session đã COMPLETED và member đã được điểm danh
-- REQ-001 sessions 1,2,3 đã COMPLETED → có task_report
-- =========================================================

-- WALLETS
INSERT INTO wallets (member_id, wallet_name, balance, description, created_at) VALUES
  (1, 'Quy Chung He Thong',   0, 'Quy chinh cua to chuc, ghi nhan toan bo thu chi',  '2026-01-01 08:00:00'),
  (1, 'Quy Dong Gop Member',  0, 'Nhan cac khoan dong gop tu thanh vien',              '2026-01-01 08:00:00'),
  (6, 'Quy Team Drone & UAV', 0, 'Quan ly chi phi hoat dong Team Drone & UAV',         '2026-01-01 09:00:00'),
  (7, 'Quy Team Arm Bot',     0, 'Quan ly chi phi hoat dong Team Arm Bot',              '2026-01-01 09:00:00');

-- wallet_id: 1=Quy Chung, 2=Quy Dong Gop, 3=Quy Drone, 4=Quy ArmBot

-- TASK_REPORTS (chỉ cho REQ-001 sessions đã COMPLETED, member đã checkin+checkout)
INSERT INTO task_reports (member_id, request_id, session_id, title, description, start_at, end_at, created_at) VALUES
  -- S1 completed: Teacher (member=8) và TA (member=16) cùng viết báo cáo
  (8,  1, 1, 'Bao cao Drone CB S1 - Le Quy Don',
   'Hoc sinh hung thu, nam duoc ly thuyet bay va quy dinh UAV',
   '2026-03-06 08:00:00', '2026-03-06 10:00:00', '2026-03-06 11:00:00'),

  (16, 1, 1, 'Bao cao TA - Drone CB S1 - Le Quy Don',
   'Ho tro hoc sinh thao lap drone, giai thich cac linh kien',
   '2026-03-06 08:00:00', '2026-03-06 10:00:00', '2026-03-06 11:30:00'),

  -- S2 completed: Teacher (member=8)
  (8,  1, 2, 'Bao cao Drone CB S2 - Le Quy Don',
   'Hoc sinh thao lap thanh thao, 1 ban lam gay canh quat - da xu ly',
   '2026-03-09 08:00:00', '2026-03-09 10:00:00', '2026-03-09 11:00:00'),

  -- S3 completed: Teacher (member=8)
  (8,  1, 3, 'Bao cao Drone CB S3 - Le Quy Don',
   'Tat ca hoc sinh thuc hien takeoff/landing thanh cong, 1 ban un trong san',
   '2026-03-12 08:00:00', '2026-03-12 10:00:00', '2026-03-12 11:00:00');

-- task_report_id: 1,2,3,4

-- TRANSACTIONS (chỉ tạo khi expense APPROVED hoặc contribution)
-- transaction_id=1: van chuyen S1 (approved)
-- transaction_id=2: mua nuoc S1 (approved)
-- transaction_id=3: in tai lieu S1 (approved)
-- transaction_id=4: van chuyen S3 (approved)
-- transaction_id=5: mua canh quat thay the (approved)
-- transaction_id=6: dong gop Vu Hoang Long
-- transaction_id=7: dong gop Dang Thi Mai
INSERT INTO transactions (wallet_id, amount, transactiontype, description, transaction_date, created_by) VALUES
  -- EXPENSE transactions (type=1, trừ balance)
  (3, 150000, 1, 'Van chuyen thiet bi drone den THPT Le Quy Don - S1', '2026-03-07 09:00:00', 8),
  (3,  80000, 1, 'Mua nuoc uong cho team buoi day S1 tai Le Quy Don',   '2026-03-07 09:05:00', 8),
  (3, 120000, 1, 'In tai lieu handout cho hoc sinh buoi Drone CB S1',   '2026-03-07 09:10:00', 16),
  (3, 150000, 1, 'Van chuyen thiet bi drone den THPT Le Quy Don - S3', '2026-03-13 09:00:00', 8),
  (3, 800000, 1, 'Mua canh quat thay the cho DJI Tello bi hong sau S2','2026-03-10 14:00:00', 6),
  -- CONTRIBUTION transactions (type=2, cộng balance)
  (2, 200000, 2, 'Dong gop quy thang 3/2026 - Vu Hoang Long',  '2026-03-01 08:00:00', 8),
  (2, 200000, 2, 'Dong gop quy thang 3/2026 - Dang Thi Mai',   '2026-03-01 09:00:00', 9);

-- EXPENSES
-- status: 1=PENDING, 2=APPROVED, 3=REJECTED
INSERT INTO expenses (
  task_report_id, transaction_id, amount, description,
  approved_by_member_id, approved_at, reject_reason, status, created_at
) VALUES
  -- task_report 1 (Teacher=8, S1): 3 khoan, 2 approved + 1 pending
  (1, 1, 150000, 'Van chuyen thiet bi drone den THPT Le Quy Don S1',
   1, '2026-03-07 09:00:00', NULL, 2, '2026-03-06 11:00:00'),

  (1, 2,  80000, 'Mua nuoc uong cho team buoi day S1',
   1, '2026-03-07 09:05:00', NULL, 2, '2026-03-06 11:05:00'),

  (2, 3, 120000, 'In tai lieu handout cho hoc sinh buoi Drone CB S1',
   1, '2026-03-07 09:10:00', NULL, 2, '2026-03-06 11:30:00'),

  -- task_report 3 (Teacher=8, S2): 1 expense REJECTED (thiếu hóa đơn)
  (3, NULL, 90000, 'Mua bang dinh de dan so do drone len bang',
   1, '2026-03-10 10:00:00',
   'Khoan chi nay can kem hoa don hop le, vui long bo sung',
   3, '2026-03-09 11:00:00'),

  -- task_report 3 resubmit sau khi bị reject: PENDING (đang chờ)
  (3, NULL, 90000, 'Mua bang dinh de dan so do drone len bang (bo sung hoa don)',
   NULL, NULL, NULL, 1, '2026-03-11 09:00:00'),

  -- task_report 4 (Teacher=8, S3): 1 expense APPROVED
  (4, 4, 150000, 'Van chuyen thiet bi drone den THPT Le Quy Don S3',
   1, '2026-03-13 09:00:00', NULL, 2, '2026-03-12 11:00:00'),

  -- Không gắn task_report: TL Drone(6) mua canh quat thay the → APPROVED
  (NULL, 5, 800000, 'Mua canh quat thay the cho DJI Tello bi hong sau S2',
   1, '2026-03-10 14:00:00', NULL, 2, '2026-03-09 14:00:00'),

  -- Không gắn task_report: TA Dinh Thi Bich(17) - PENDING chờ duyệt
  (NULL, NULL, 500000, 'In tai lieu 35 bo cho toan khoa Drone CB',
   NULL, NULL, NULL, 1, '2026-03-10 10:00:00');

-- CONTRIBUTIONS
INSERT INTO contributions (member_id, transaction_id, amount, description, payment_img, created_at) VALUES
  (8,  6, 200000, 'Dong gop quy thang 3/2026', NULL, '2026-03-01 08:00:00'),  -- Vu Hoang Long
  (9,  7, 200000, 'Dong gop quy thang 3/2026', NULL, '2026-03-01 09:00:00');  -- Dang Thi Mai


-- =========================================================
-- Z) CONTRACTS
-- =========================================================
INSERT INTO contracts (created_by_member_id, session_id, amount, contract_code, is_paid, created_at, updated_at) VALUES
  -- REQ-001 sessions (completed)
  (6, 1, 3000000, 'CTR-2026-001-S1', true,  '2026-03-02 10:00:00', '2026-03-06 11:00:00'),
  (6, 2, 3000000, 'CTR-2026-001-S2', true,  '2026-03-02 10:00:00', '2026-03-09 11:00:00'),
  (6, 3, 3000000, 'CTR-2026-001-S3', true,  '2026-03-02 10:00:00', '2026-03-12 11:00:00'),
  -- REQ-003 sessions (assigned, chưa diễn ra → chưa paid)
  (6, 6, 3500000, 'CTR-2026-003-S1', false, '2026-03-12 10:00:00', '2026-03-12 10:00:00'),
  (6, 7, 3500000, 'CTR-2026-003-S2', false, '2026-03-12 10:00:00', '2026-03-12 10:00:00'),
  (6, 8, 3500000, 'CTR-2026-003-S3', false, '2026-03-12 10:00:00', '2026-03-12 10:00:00');


-- =========================================================
-- AA) NOTIFICATIONS
-- =========================================================
INSERT INTO notifications (member_id, type, title, message, created_at, read_at) VALUES
  -- REQ-001 flow
  (4,  'REQUEST',    'Yeu cau REQ-001 da duoc tao',
   'Yeu cau REQ-2026-001 Drone Co Ban - THPT Le Quy Don da gui thanh cong, dang cho phe duyet.',
   '2026-02-28 10:05:00', '2026-02-28 10:10:00'),

  (1,  'REQUEST',    'Co yeu cau moi can duyet',
   'PC Nguyen Thi Hoa da tao REQ-2026-001 - Drone Co Ban tai THPT Le Quy Don. Vui long duyet.',
   '2026-02-28 10:05:00', '2026-03-02 09:00:00'),

  (6,  'REQUEST',    'REQ-001 da duoc phe duyet - can phan cong',
   'REQ-2026-001 Drone CB - THPT Le Quy Don da duoc phe duyet. Phan cong GV va TA cho 3 buoi hoc.',
   '2026-03-02 09:05:00', '2026-03-02 09:30:00'),

  (8,  'ASSIGNMENT', 'Ban duoc phan cong day buoi hoc',
   'TL Le Anh Khoa da phan cong ban day 3 buoi Drone Co Ban tai THPT Le Quy Don (06-12/03/2026).',
   '2026-03-02 10:05:00', '2026-03-02 10:30:00'),

  (16, 'ASSIGNMENT', 'Ban duoc phan cong lam TA',
   'TL Le Anh Khoa da phan cong ban lam TA 3 buoi Drone CB tai THPT Le Quy Don. Xac nhan trong 24h.',
   '2026-03-02 10:10:00', '2026-03-02 11:00:00'),

  (8,  'ASSIGNMENT', 'Phan cong cua ban da duoc Manager duyet',
   'Manager da phe duyet phan cong day 3 buoi Drone CB - THPT Le Quy Don chinh thuc tu 06/03/2026.',
   '2026-03-03 09:05:00', '2026-03-03 09:30:00'),

  -- REQ-002 flow: cancel
  (5,  'REQUEST',    'REQ-002 bi Manager huy',
   'Manager da huy REQ-2026-002 ArmBot Co Ban - THPT Tran Dai Nghia. Ly do: truong doi lich sang thang 4.',
   '2026-03-14 15:05:00', '2026-03-14 15:30:00'),

  (12, 'SESSION',    'Session bi huy - REQ-002',
   'Cac buoi hoc ArmBot CB tai THPT Tran Dai Nghia (09 & 12/03/2026) bi huy do Request bi Manager huy.',
   '2026-03-14 15:05:00', '2026-03-14 16:00:00'),

  -- REQ-003 flow: published
  (4,  'REQUEST',    'REQ-003 da duoc phe duyet',
   'REQ-2026-003 Drone Lap Trinh - THPT NTMK da duoc Manager phe duyet. Dang trong qua trinh phan cong.',
   '2026-03-12 09:05:00', '2026-03-12 09:30:00'),

  (6,  'REQUEST',    'REQ-003 - Phan cong xong, dang cho Manager duyet',
   'Tat ca assignment REQ-003 da duoc TL phan cong. Dang cho Manager phe duyet de chuyen sang Published.',
   '2026-03-13 12:00:00', '2026-03-13 14:00:00'),

  -- REQ-004 flow: assignment rejected
  (7,  'ASSIGNMENT', 'Assignment REQ-004 S10 bi Manager tu choi',
   'Manager tu choi assignment TA Tran Van Son buoi 2 REQ-004. Ly do: lich bi xung dot. Vui long phan cong lai.',
   '2026-03-18 09:05:00', '2026-03-18 09:30:00'),

  -- REQ-005 flow: rejected 2 lần
  (4,  'REQUEST',    'REQ-005 bi Manager tu choi - Can chinh sua',
   E'Manager tu choi REQ-2026-005 STEM Summer Camp lan 1. Ly do: trung lich noi bo ngay 07/04/2026.',
   '2026-03-08 10:00:00', '2026-03-08 10:30:00'),

  (4,  'REQUEST',    'REQ-005 bi Manager tu choi lan 2 - Can chinh sua',
   E'Manager tu choi REQ-2026-005 lan 2. Ly do: so luong TA yeu cau (5) vuot kha nang cung ung. Giam xuong 3.',
   '2026-03-15 14:00:00', '2026-03-15 14:30:00'),

  (1,  'REQUEST',    'REQ-005 da duoc chinh sua, cho duyet lai',
   'PC Nguyen Thi Hoa da chinh sua REQ-2026-005 STEM Summer Camp va nop lai. Vui long xem xet.',
   '2026-03-20 10:05:00', NULL),

  -- Borrowing notifications
  (8,  'BORROWING',  'Phieu muon thiet bi tao thanh cong',
   'Phieu muon: DJI Tello EDU #3 (EQ-TELLO-003). Nguoi cho muon: Tran Quoc Bao. Han tra: 10/03/2026.',
   '2026-03-06 07:05:00', '2026-03-06 07:30:00'),

  (10, 'BORROWING',  'Nhac nho: Thiet bi Raspberry Pi qua han tra va bi bao mat',
   'RPi 4B #2 (EQ-RPI-002) cua ban da qua han tra 8 ngay (han: 12/03/2026) va da duoc bao la mat. Vui long lien he ngay.',
   '2026-03-20 08:00:00', NULL),

  -- Expense notifications
  (8,  'TRANSACTION', 'Cac khoan chi buoi S1 da duoc Manager duyet',
   'Manager phe duyet 2 khoan chi Drone CB S1: van chuyen 150k, nuoc 80k.',
   '2026-03-07 09:15:00', '2026-03-07 09:45:00'),

  (16, 'TRANSACTION', 'Khoan chi in tai lieu da duoc Manager duyet',
   'Manager phe duyet Expense 120.000 VND - In tai lieu handout buoi S1.',
   '2026-03-07 09:15:00', '2026-03-07 10:00:00'),

  (8,  'TRANSACTION', 'Khoan chi mua bang dinh bi Manager tu choi',
   'Manager tu choi Expense 90.000 VND - Mua bang dinh. Ly do: can kem hoa don hop le.',
   '2026-03-10 10:05:00', '2026-03-10 10:30:00'),

  -- Contribution notifications
  (8,  'TRANSACTION', 'Dong gop quy thanh cong',
   'Ban da dong gop 200.000 VND vao Quy Dong Gop Member thang 3/2026. Cam on su dong gop.',
   '2026-03-01 08:05:00', '2026-03-01 08:30:00'),

  (9,  'TRANSACTION', 'Dong gop quy thanh cong',
   'Ban da dong gop 200.000 VND vao Quy Dong Gop Member thang 3/2026. Cam on su dong gop.',
   '2026-03-01 09:05:00', '2026-03-01 09:30:00');


-- =========================================================
-- =========================================================
-- AB) AUDIT LOGS
-- entity_type theo tài liệu:
--   1=ASSIGNMENT, 2=ATTENDANCE, 3=AUTH_SESSION, 4=BORROWING,
--   5=CATEGORY, 6=COURSE, 7=EQUIPMENT, 8=RESERVATION,
--   9=EVENT, 10=USER, 11=MEMBER, 12=REQUEST, 13=SESSION,
--   14=SKILL, 15=SUBJECT_SESSION, 16=SUBJECT,
--   17=TASK_REPORT, 18=TEAM, 19=TOPIC, 20=TRANSACTION
-- NOTE: EntityId tương ứng theo từng entity_type (xem doc)
-- user_id mapping:
--   1=manager, 2=equipmgr1, 3=equipmgr2, 4=PC1, 5=PC2
--   6=TL Drone, 7=TL ArmBot
--   8=Teacher Drone1, 9=Teacher Drone2, 10=Teacher Drone3, 11=Teacher Drone4
--   12=Teacher ArmBot1, 13=Teacher ArmBot2
--   16=TA Drone1, 17=TA Drone2
-- =========================================================
INSERT INTO audit_logs (user_id, action, entity_type, entity_id, description, created_at) VALUES

  -- =====================================================
  -- entity_type=1: ASSIGNMENT (EntityId = AssignmentId)
  -- =====================================================
  -- 1. ASSIGN_MEMBER: TL Drone phân công Teacher Drone1 (member=8) cho session 1
  (6, 'ASSIGN_MEMBER', 1, 1,
   'Team Leader Le Anh Khoa đã phân công Vu Hoang Long (MemberId: 8) dạy buổi 1 - REQ-2026-001',
   '2026-03-02 10:00:00'),

  -- 1. ASSIGN_MEMBER: TL Drone phân công TA Drone1 (member=16) cho session 1
  (6, 'ASSIGN_MEMBER', 1, 2,
   'Team Leader Le Anh Khoa đã phân công Phan Van An (MemberId: 16) dạy buổi 1 - REQ-2026-001',
   '2026-03-02 10:05:00'),

  -- 1. ASSIGN_MEMBER: TL ArmBot phân công Teacher ArmBot1 (member=12) cho session 4
  (7, 'ASSIGN_MEMBER', 1, 7,
   'Team Leader Pham Thi Ngoc đã phân công Trinh Van Nam (MemberId: 12) dạy buổi 1 - REQ-2026-002',
   '2026-03-06 10:00:00'),

  -- 1. ASSIGN_MEMBER: TL Drone phân công cho REQ-003 session 6
  (6, 'ASSIGN_MEMBER', 1, 11,
   'Team Leader Le Anh Khoa đã phân công Vu Hoang Long (MemberId: 8) dạy buổi 1 - REQ-2026-003',
   '2026-03-13 10:00:00'),

  -- 1. ASSIGN_MEMBER: TL ArmBot phân công cho REQ-003 session 8 (2 team)
  (7, 'ASSIGN_MEMBER', 1, 15,
   'Team Leader Pham Thi Ngoc đã phân công Hoang Thi Yen (MemberId: 13) dạy buổi 3 - REQ-2026-003',
   '2026-03-13 11:00:00'),

  -- 1. ASSIGN_MEMBER: TL ArmBot phân công cho REQ-004 session 9
  (7, 'ASSIGN_MEMBER', 1, 19,
   'Team Leader Pham Thi Ngoc đã phân công Ly Minh Tuan (MemberId: 14) dạy buổi 1 - REQ-2026-004',
   '2026-03-17 10:00:00'),

  -- 1. ASSIGN_MEMBER: TL ArmBot phân công TA cho REQ-004 session 10 (sau bị reject)
  (7, 'ASSIGN_MEMBER', 1, 23,
   'Team Leader Pham Thi Ngoc đã phân công Tran Van Son (MemberId: 24) dạy buổi 2 - REQ-2026-004',
   '2026-03-17 10:05:00'),

  -- 1. ASSIGN_MEMBER: TL ArmBot phân công lại TA mới sau khi bị reject
  (7, 'ASSIGN_MEMBER', 1, 22,
   'Team Leader Pham Thi Ngoc đã phân công Vo Thi Tam (MemberId: 25) dạy buổi 2 - REQ-2026-004',
   '2026-03-19 10:10:00'),

  -- 2. APPROVE_ASSIGNMENT: Manager duyệt assignment REQ-001
  (1, 'APPROVE_ASSIGNMENT', 1, 1,
   'Manager Nguyen Van Minh đã phê duyệt phân công Vu Hoang Long (MemberId: 8) dạy buổi 1 - REQ-2026-001',
   '2026-03-03 09:00:00'),

  (1, 'APPROVE_ASSIGNMENT', 1, 2,
   'Manager Nguyen Van Minh đã phê duyệt phân công Phan Van An (MemberId: 16) dạy buổi 1 - REQ-2026-001',
   '2026-03-03 09:05:00'),

  -- 2. APPROVE_ASSIGNMENT: Manager duyệt assignment REQ-002 (trước khi cancel)
  (1, 'APPROVE_ASSIGNMENT', 1, 7,
   'Manager Nguyen Van Minh đã phê duyệt phân công Trinh Van Nam (MemberId: 12) dạy buổi 1 - REQ-2026-002',
   '2026-03-07 09:00:00'),

  -- 2. APPROVE_ASSIGNMENT: Manager duyệt assignment REQ-003
  (1, 'APPROVE_ASSIGNMENT', 1, 11,
   'Manager Nguyen Van Minh đã phê duyệt phân công Vu Hoang Long (MemberId: 8) dạy buổi 1 - REQ-2026-003',
   '2026-03-14 09:00:00'),

  (1, 'APPROVE_ASSIGNMENT', 1, 15,
   'Manager Nguyen Van Minh đã phê duyệt phân công Hoang Thi Yen (MemberId: 13) dạy buổi 3 - REQ-2026-003',
   '2026-03-14 09:10:00'),

  -- 3. REJECT_ASSIGNMENT: Manager reject TA Tran Van Son REQ-004 session 10
  (1, 'REJECT_ASSIGNMENT', 1, 23,
   'Manager Nguyen Van Minh đã từ chối phân công lần 1 cho Tran Van Son (MemberId: 24) dạy buổi 2 - REQ-2026-004. Lý do: Lịch bị xung đột với session khác.',
   '2026-03-18 09:00:00'),

  -- =====================================================
  -- entity_type=2: ATTENDANCE (EntityId = SessionId)
  -- =====================================================
  -- 1. CHECK_IN: TL Drone check-in 2 thành viên session 1
  (6, 'CHECK_IN', 2, 1,
   'Le Anh Khoa đã check-in 2 thành viên (MemberId: 8, 16) tại buổi 1 - REQ-2026-001',
   '2026-03-06 07:58:00'),

  -- 1. CHECK_IN: TL Drone check-in session 2
  (6, 'CHECK_IN', 2, 2,
   'Le Anh Khoa đã check-in 2 thành viên (MemberId: 8, 16) tại buổi 2 - REQ-2026-001',
   '2026-03-09 08:02:00'),

  -- 1. CHECK_IN: TL Drone check-in session 3
  (6, 'CHECK_IN', 2, 3,
   'Le Anh Khoa đã check-in 2 thành viên (MemberId: 8, 16) tại buổi 3 - REQ-2026-001',
   '2026-03-12 07:59:00'),

  -- 2. CHECK_OUT: TL Drone check-out 2 thành viên session 1
  (6, 'CHECK_OUT', 2, 1,
   'Le Anh Khoa đã check-out 2 thành viên (MemberId: 8, 16) tại buổi 1 - REQ-2026-001',
   '2026-03-06 10:05:00'),

  -- 2. CHECK_OUT: TL Drone check-out session 2
  (6, 'CHECK_OUT', 2, 2,
   'Le Anh Khoa đã check-out 2 thành viên (MemberId: 8, 16) tại buổi 2 - REQ-2026-001',
   '2026-03-09 10:00:00'),

  -- 2. CHECK_OUT: TL Drone check-out session 3
  (6, 'CHECK_OUT', 2, 3,
   'Le Anh Khoa đã check-out 2 thành viên (MemberId: 8, 16) tại buổi 3 - REQ-2026-001',
   '2026-03-12 10:05:00'),

  -- 3. DELEGATE_ATTENDANCE: Teacher Drone1 ủy quyền điểm danh cho TA Drone1 session 3
  (8, 'DELEGATE_ATTENDANCE', 2, 3,
   'Vu Hoang Long đã uỷ quyền điểm danh cho Phan Van An (MemberId: 16) tại buổi 3 - REQ-2026-001',
   '2026-03-12 07:50:00'),

  -- =====================================================
  -- entity_type=3: AUTH SESSION (EntityId = AuthSessionId)
  -- =====================================================
  -- 1. LOGIN: Manager đăng nhập
  (1, 'LOGIN', 3, 1,
   'Người dùng manager@fpt.edu.vn đã đăng nhập từ thiết bị MacBook Pro (macOS)',
   '2026-03-02 08:55:00'),

  -- 1. LOGIN: TL Drone đăng nhập
  (6, 'LOGIN', 3, 2,
   'Người dùng tl.drone@fpt.edu.vn đã đăng nhập từ thiết bị iPhone 15 (iOS)',
   '2026-03-02 09:50:00'),

  -- 2. LOGOUT: PC1 đăng xuất
  (4, 'LOGOUT', 3, 3,
   'Người dùng pc1@fpt.edu.vn đã đăng xuất khỏi thiết bị Chrome Windows (web)',
   '2026-03-02 10:30:00'),

  -- =====================================================
  -- entity_type=4: BORROWING (EntityId = BorrowingId)
  -- =====================================================
  -- 1. CREATE_BORROWING: EquipMgr1 tạo borrowing #1 (Tello#3)
  (2, 'CREATE_BORROWING', 4, 1,
   'Vu Hoang Long đã mượn 1 thiết bị từ Tran Quoc Bao (MemberId: 2) từ 06/03/2026 đến 10/03/2026. Thiết bị: EQ-TELLO-003. Session: REQ-2026-001',
   '2026-03-06 07:00:00'),

  -- 1. CREATE_BORROWING: EquipMgr1 tạo borrowing #2 (Dobot#3)
  (2, 'CREATE_BORROWING', 4, 2,
   'Trinh Van Nam đã mượn 1 thiết bị từ Tran Quoc Bao (MemberId: 2) từ 15/03/2026 đến 28/03/2026. Thiết bị: EQ-DOBOT-003. Session: REQ-2026-002',
   '2026-03-15 09:00:00'),

  -- 1. CREATE_BORROWING: EquipMgr2 tạo borrowing #3 (RPi#2)
  (3, 'CREATE_BORROWING', 4, 3,
   'Bui Van Hung đã mượn 1 thiết bị từ Nguyen Lan Anh (MemberId: 3) từ 05/03/2026 đến 12/03/2026. Thiết bị: EQ-RPI-002. Session: REQ-2026-001',
   '2026-03-05 14:00:00'),

  -- 2. ADD_EQUIPMENT_TO_BORROWING: thêm thiết bị vào borrowing #1
  (2, 'ADD_EQUIPMENT_TO_BORROWING', 4, 1,
   'Tran Quoc Bao đã thêm thiết bị vào phiếu mượn (BorrowingId: 1). Thiết bị: EQ-TELLO-003 (Id: 3).',
   '2026-03-06 07:02:00'),

  -- 3. UPDATE_EQUIPMENT_BORROWING: cập nhật trạng thái Tello#3 → RETURNED
  (2, 'UPDATE_EQUIPMENT_BORROWING', 4, 1,
   'Tran Quoc Bao đã cập nhật trạng thái thiết bị trong phiếu mượn (BorrowingId: 1). Chi tiết: {EBId: 1 → Returned}.',
   '2026-03-10 16:30:00'),

  -- 3. UPDATE_EQUIPMENT_BORROWING: RPi#2 báo mất → LOST
  (3, 'UPDATE_EQUIPMENT_BORROWING', 4, 3,
   'Nguyen Lan Anh đã cập nhật trạng thái thiết bị trong phiếu mượn (BorrowingId: 3). Chi tiết: {EBId: 3 → Lost}.',
   '2026-03-20 08:05:00'),

  -- =====================================================
  -- entity_type=5: CATEGORY (EntityId = CategoryId)
  -- =====================================================
  -- 1. CREATE_CATEGORY
  (1, 'CREATE_CATEGORY', 5, 1,
   'Nguyen Van Minh đã tạo category "Drone & UAV" (ID: 1).',
   '2026-01-10 09:00:00'),

  -- 2. UPDATE_CATEGORY
  (1, 'UPDATE_CATEGORY', 5, 3,
   'Nguyen Van Minh đã cập nhật category "Thiet bi Dien tu" (ID: 3). Thay đổi: {Mô tả: "Cu" → "Arduino, Raspberry Pi, cam bien va linh kien dien tu"}.',
   '2026-01-15 10:00:00'),

  -- 3. DELETE_CATEGORY (giả định xóa 1 category test)
  (1, 'DELETE_CATEGORY', 5, 99,
   'Nguyen Van Minh đã xóa category "Test Category" (ID: 99).',
   '2026-01-12 11:00:00'),

  -- =====================================================
  -- entity_type=6: COURSE (EntityId = CourseId)
  -- =====================================================
  -- 1. CREATE_COURSE
  (1, 'CREATE_COURSE', 6, 1,
   'Nguyen Van Minh đã tạo khóa học "Drone Co Ban" (Code: CRS-DRONE-BAS). SubjectIds: 1, 2.',
   '2026-01-10 09:30:00'),

  -- 2. UPDATE_COURSE
  (1, 'UPDATE_COURSE', 6, 2,
   'Nguyen Van Minh đã cập nhật thông tin khóa học "Drone Lap Trinh Nang Cao" (Code: CRS-DRONE-ADV). Thay đổi: {Description: "cu" → "Lap trinh drone tu dong: Tello SDK, ArduPilot, Mission Planner."}.',
   '2026-01-20 14:00:00'),

  -- 3. DEACTIVATE_COURSE
  (1, 'DEACTIVATE_COURSE', 6, 5,
   'Nguyen Van Minh đã đổi trạng thái hoạt động khóa học "STEM Summer Camp" (Code: CRS-STEM-CAMP). Trạng thái: Hoạt động → Không hoạt động.',
   '2026-02-01 10:00:00'),

  -- 4. ACTIVATE_COURSE
  (1, 'ACTIVATE_COURSE', 6, 5,
   'Nguyen Van Minh đã đổi trạng thái hoạt động khóa học "STEM Summer Camp" (Code: CRS-STEM-CAMP). Trạng thái: Không hoạt động → Hoạt động.',
   '2026-02-05 09:00:00'),

  -- 5. DELETE_COURSE (giả định xóa course test)
  (1, 'DELETE_COURSE', 6, 99,
   'Nguyen Van Minh đã xóa khóa học "Test Course" (CourseId: 99).',
   '2026-01-08 15:00:00'),

  -- =====================================================
  -- entity_type=7: EQUIPMENT (EntityId = EquipmentId)
  -- =====================================================
  -- 1. CREATE_EQUIPMENT
  (2, 'CREATE_EQUIPMENT', 7, 1,
   'Tran Quoc Bao đã tạo thiết bị "DJI Tello EDU #1" (Code: EQ-TELLO-001). CategoryId: 1.',
   '2026-01-10 10:00:00'),

  (2, 'CREATE_EQUIPMENT', 7, 8,
   'Tran Quoc Bao đã tạo thiết bị "Dobot Magician #1" (Code: EQ-DOBOT-001). CategoryId: 2.',
   '2026-01-10 10:15:00'),

  -- 2. UPDATE_EQUIPMENT (cập nhật thông tin Tello#3)
  (2, 'UPDATE_EQUIPMENT', 7, 3,
   'Tran Quoc Bao đã cập nhật thông tin thiết bị "DJI Tello EDU #3" (ID: 3). Thay đổi: {Mô tả: "Drone DJI Tello EDU chiec so 3" → "Drone DJI Tello EDU - chiec so 3"}.',
   '2026-01-15 11:00:00'),

  -- 3. UPDATE_EQUIPMENT_STATUS: Race#2 → UNAVAILABLE (bảo trì)
  (2, 'UPDATE_EQUIPMENT_STATUS', 7, 6,
   'Tran Quoc Bao đã cập nhật trạng thái thiết bị "Drone dua Eachine E010 #2" (ID: 6). Trạng thái: Available → Unavailable. (Hệ thống đã tạm huỷ 0 lịch đặt trong tương lai).',
   '2026-02-10 09:00:00'),

  -- 3. UPDATE_EQUIPMENT_STATUS: RPi#2 → LOST (báo mất)
  (3, 'UPDATE_EQUIPMENT_STATUS', 7, 14,
   'Nguyen Lan Anh đã cập nhật trạng thái thiết bị "Raspberry Pi 4B 8GB #2" (ID: 14). Trạng thái: Borrowed → Lost. (Hệ thống đã tạm huỷ 0 lịch đặt trong tương lai).',
   '2026-03-20 08:10:00'),

  -- =====================================================
  -- entity_type=8: RESERVATION (EntityId = ReservationId)
  -- =====================================================
  -- 1. CREATE_RESERVATION: Manager tạo reservation cho session 1
  (1, 'CREATE_RESERVATION', 8, 1,
   'Nguyen Van Minh đã tạo lịch đặt thiết bị (ReservationId: 1) từ 06/03/2026 07:30 đến 06/03/2026 10:30. Thiết bị: EQ-TELLO-001, EQ-TELLO-002. Session: Buoi 1 - REQ-2026-001.',
   '2026-03-02 09:30:00'),

  -- 1. CREATE_RESERVATION: Manager tạo reservation cho session 6 (REQ-003)
  (1, 'CREATE_RESERVATION', 8, 4,
   'Nguyen Van Minh đã tạo lịch đặt thiết bị (ReservationId: 4) từ 21/03/2026 13:00 đến 21/03/2026 16:00. Thiết bị: EQ-TELLO-001, EQ-TELLO-002. Session: Buoi 1 - REQ-2026-003.',
   '2026-03-12 09:30:00'),

  -- 2. UPDATE_RESERVATION: cập nhật thời gian reservation #1
  (1, 'UPDATE_RESERVATION', 8, 1,
   'Nguyen Van Minh đã cập nhật lịch đặt thiết bị (ReservationId: 1). Thay đổi: Thời gian: 07:00-10:00 → 07:30-10:30. Thiết bị(Id): Không đổi. Session(Id): Không đổi.',
   '2026-03-02 09:35:00'),

  -- =====================================================
  -- entity_type=9: EVENT (EntityId = EventId)
  -- =====================================================
  -- 1. CREATE_EVENT
  (1, 'CREATE_EVENT', 9, 1,
   'Nguyen Van Minh đã tạo sự kiện "Drone Racing & Show 2026" (EventId: 1, Code: EVT-DRONECON-2026). Số buổi: 3. Chi tiết: Khai mac, Vong loai, Chung ket.',
   '2026-01-05 09:00:00'),

  -- 2. UPDATE_EVENT
  (1, 'UPDATE_EVENT', 9, 2,
   'Nguyen Van Minh đã cập nhật sự kiện "Robot Arm Challenge 2026" (EventId: 2, Code: EVT-ARMBOT-2026). Thay đổi: Description: "cu" → "Cuoc thi lap trinh canh tay robot: pick-and-place chinh xac nhat."',
   '2026-01-10 10:00:00'),

  -- 3. ACTIVATE_EVENT
  (1, 'ACTIVATE_EVENT', 9, 3,
   'Nguyen Van Minh đã kích hoạt sự kiện "STEM Festival 2026" (EventId: 3, Code: EVT-STEMFEST-2026). Trạng thái: Không hoạt động → Hoạt động.',
   '2026-01-08 11:00:00'),

  -- 4. DEACTIVATE_EVENT
  (1, 'DEACTIVATE_EVENT', 9, 3,
   'Nguyen Van Minh đã vô hiệu hóa sự kiện "STEM Festival 2026" (EventId: 3, Code: EVT-STEMFEST-2026). Trạng thái: Hoạt động → Không hoạt động.',
   '2026-01-07 15:00:00'),

  -- 5. DELETE_EVENT (giả định xóa event test)
  (1, 'DELETE_EVENT', 9, 99,
   'Nguyen Van Minh đã xóa sự kiện "Test Event" (EventId: 99).',
   '2026-01-06 16:00:00'),

  -- =====================================================
  -- entity_type=10: USER (EntityId = UserId)
  -- =====================================================
  -- 1. CREATE_USER: Manager tạo user TL Drone
  (1, 'CREATE_USER', 10, 6,
   'Nguyen Van Minh đã tạo user ''tl.drone@fpt.edu.vn'' với roleId 2. MemberInfo: Le Anh Khoa - Team Drone & UAV.',
   '2026-01-15 09:00:00'),

  -- 1. CREATE_USER: Manager tạo user EquipMgr1
  (1, 'CREATE_USER', 10, 2,
   'Nguyen Van Minh đã tạo user ''equipmgr1@fpt.edu.vn'' với roleId 6. MemberInfo: Tran Quoc Bao.',
   '2026-01-15 09:10:00'),

  -- 2. FORGOT_PASSWORD: PC2 yêu cầu reset mật khẩu
  (5, 'FORGOT_PASSWORD', 10, 5,
   'Yêu cầu OTP reset mật khẩu cho email ''pc2@fpt.edu.vn''.',
   '2026-02-20 08:00:00'),

  -- 3. RESET_PASSWORD: PC2 reset mật khẩu thành công
  (5, 'RESET_PASSWORD', 10, 5,
   'User ''pc2@fpt.edu.vn'' đã reset mật khẩu thành công.',
   '2026-02-20 08:05:00'),

  -- 4. CHANGE_PASSWORD: Teacher Drone1 tự đổi mật khẩu
  (8, 'CHANGE_PASSWORD', 10, 8,
   'User ''teacher.drone1@fpt.edu.vn'' đã tự đổi mật khẩu.',
   '2026-02-25 14:00:00'),

  -- 5. ACTIVATE_USER: Manager kích hoạt tài khoản TA Drone1
  (1, 'ACTIVATE_USER', 10, 16,
   'Nguyen Van Minh đã kích hoạt tài khoản ''ta.drone1@fpt.edu.vn''.',
   '2026-01-16 09:30:00'),

  -- 6. DEACTIVATE_USER: Manager tạm khóa tài khoản TA Drone5 (test case)
  (1, 'DEACTIVATE_USER', 10, 20,
   'Nguyen Van Minh đã vô hiệu hóa tài khoản ''ta.drone5@fpt.edu.vn''.',
   '2026-03-01 11:00:00'),

  -- 7. ASSIGN_ROLE: Manager đổi role (test case - đổi rồi đổi lại)
  (1, 'ASSIGN_ROLE', 10, 20,
   'Quản lý ''manager@fpt.edu.vn'' đã gán vai trò cho User ''ta.drone5@fpt.edu.vn'' từ ''ta'' → ''teacher''.',
   '2026-01-20 10:00:00'),

  -- =====================================================
  -- entity_type=11: MEMBER (EntityId = MemberId)
  -- =====================================================
  -- 1. UPDATE_MEMBER: Teacher Drone1 cập nhật thông tin cá nhân
  (8, 'UPDATE_MEMBER', 11, 8,
   'teacher.drone1@fpt.edu.vn đã cập nhật thông tin cá nhân. Thay đổi: {Số điện thoại: "0901111005" → "0909111005"; Địa chỉ: "90 CMT8, Q3" → "90 Cach Mang Thang 8, Q3, TP.HCM"}.',
   '2026-02-25 14:05:00'),

  -- 1. UPDATE_MEMBER: TL ArmBot cập nhật thông tin ngân hàng
  (7, 'UPDATE_MEMBER', 11, 7,
   'tl.armbot@fpt.edu.vn đã cập nhật thông tin cá nhân. Thay đổi: {Mã ngân hàng: "TCB" → "VCB"; Tên ngân hàng: "Techcombank" → "Vietcombank"}.',
   '2026-03-01 09:00:00'),

  -- =====================================================
  -- entity_type=12: REQUEST (EntityId = RequestId)
  -- =====================================================
  -- 1. CREATE_REQUEST
  (4, 'CREATE_REQUEST', 12, 1,
   'PC Nguyen Thi Hoa đã tạo yêu cầu REQ-2026-001 "Drone Co Ban - THPT Le Quy Don" cho khóa CRS-DRONE-BAS. Số buổi: 3.',
   '2026-02-28 10:00:00'),

  (5, 'CREATE_REQUEST', 12, 2,
   'PC Tran Minh Duc đã tạo yêu cầu REQ-2026-002 "ArmBot Co Ban - THPT Tran Dai Nghia" cho khóa CRS-ARM-BAS. Số buổi: 2.',
   '2026-03-03 09:00:00'),

  (4, 'CREATE_REQUEST', 12, 3,
   'PC Nguyen Thi Hoa đã tạo yêu cầu REQ-2026-003 "Drone Lap Trinh - THPT Nguyen Thi Minh Khai" cho khóa CRS-DRONE-ADV. Số buổi: 3.',
   '2026-03-10 14:00:00'),

  (5, 'CREATE_REQUEST', 12, 4,
   'PC Tran Minh Duc đã tạo yêu cầu REQ-2026-004 "ArmBot Nang Cao - THPT Gia Dinh" cho khóa CRS-ARM-ADV. Số buổi: 2.',
   '2026-03-13 10:00:00'),

  (4, 'CREATE_REQUEST', 12, 5,
   'PC Nguyen Thi Hoa đã tạo yêu cầu REQ-2026-005 "STEM Summer Camp 2026" cho khóa CRS-STEM-CAMP. Số buổi: 3.',
   '2026-03-01 09:00:00'),

  (4, 'CREATE_REQUEST', 12, 6,
   'PC Nguyen Thi Hoa đã tạo yêu cầu REQ-2026-006 "Drone Racing & Show 2026" cho sự kiện EVT-DRONECON-2026. Số buổi: 1.',
   '2026-03-19 14:00:00'),

  -- 2. UPDATE_REQUEST (PC sửa REQ-005 sau khi bị reject lần 2)
  (4, 'UPDATE_REQUEST', 12, 5,
   'PC Nguyen Thi Hoa đã cập nhật yêu cầu REQ-2026-005. Thay đổi: {Ngày bắt đầu: "07/04/2026" → "14/04/2026"; TA yêu cầu: 5 → 3; Ghi chú: cập nhật theo phản hồi Manager}.',
   '2026-03-20 10:00:00'),

  -- 3. REJECT_REQUEST: Manager reject REQ-005 lần 1
  (1, 'REJECT_REQUEST', 12, 5,
   'Manager Nguyen Van Minh đã từ chối yêu cầu REQ-2026-005 lần 1. Lý do: Thời gian tổ chức trùng với lịch nội bộ FSTEM ngày 07/04/2026.',
   '2026-03-08 10:00:00'),

  -- 3. REJECT_REQUEST: Manager reject REQ-005 lần 2
  (1, 'REJECT_REQUEST', 12, 5,
   'Manager Nguyen Van Minh đã từ chối yêu cầu REQ-2026-005 lần 2. Lý do: Số lượng TA yêu cầu (5 người) vượt quá khả năng cung ứng hiện tại. Vui lòng giảm xuống còn 3 người.',
   '2026-03-15 14:00:00'),

  -- 4. APPROVE_REQUEST
  (1, 'APPROVE_REQUEST', 12, 1,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-001 "Drone Co Ban - THPT Le Quy Don". Đã tạo 3 session và 3 reservation tương ứng.',
   '2026-03-02 09:00:00'),

  (1, 'APPROVE_REQUEST', 12, 2,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-002 "ArmBot Co Ban - THPT Tran Dai Nghia". Đã tạo 2 session và reservation tương ứng.',
   '2026-03-05 10:00:00'),

  (1, 'APPROVE_REQUEST', 12, 3,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-003 "Drone Lap Trinh - THPT NTMK". Đã tạo 3 session và 3 reservation tương ứng.',
   '2026-03-12 09:00:00'),

  (1, 'APPROVE_REQUEST', 12, 4,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-004 "ArmBot Nang Cao - THPT Gia Dinh". Đã tạo 2 session.',
   '2026-03-15 14:00:00'),

  -- 5. CANCEL_REQUEST: Manager cancel REQ-002
  (1, 'CANCEL_REQUEST', 12, 2,
   'Manager Nguyen Van Minh đã hủy yêu cầu REQ-2026-002 "ArmBot Co Ban - THPT Tran Dai Nghia". Lý do: Trường yêu cầu đổi lịch sang tháng 4. Đã hủy 2 session liên quan (status: Assigned → Cancelled).',
   '2026-03-14 15:00:00'),

  -- =====================================================
  -- entity_type=13: SESSION (EntityId = SessionId)
  -- =====================================================
  -- 1. UPDATE_SESSION: PC1 cập nhật địa điểm session 6
  (4, 'UPDATE_SESSION', 13, 6,
   'PC Nguyen Thi Hoa đã cập nhật thông tin buổi học (SessionId: 6). Thay đổi: {Địa điểm: "NTMK - Lab 201" → "NTMK - Lab 203"}.',
   '2026-03-11 14:00:00'),

  -- 1. UPDATE_SESSION: PC2 cập nhật ghi chú session 9
  (5, 'UPDATE_SESSION', 13, 9,
   'PC Tran Minh Duc đã cập nhật thông tin buổi học (SessionId: 9). Thay đổi: {Ghi chú: "" → "Dobot pick-and-place Python SDK"}.',
   '2026-03-14 10:00:00'),

  -- 2. CANCEL_SESSION: session 4 và 5 bị cancel theo request
  (1, 'CANCEL_SESSION', 13, 4,
   'Manager Nguyen Van Minh đã hủy buổi học (SessionId: 4) - Buổi 1 REQ-2026-002 do Request bị hủy.',
   '2026-03-14 15:01:00'),

  (1, 'CANCEL_SESSION', 13, 5,
   'Manager Nguyen Van Minh đã hủy buổi học (SessionId: 5) - Buổi 2 REQ-2026-002 do Request bị hủy.',
   '2026-03-14 15:02:00'),

  -- =====================================================
  -- entity_type=14: SKILL (EntityId = SkillId)
  -- =====================================================
  -- 1. CREATE_SKILL
  (1, 'CREATE_SKILL', 14, 1,
   'Nguyen Van Minh đã tạo kỹ năng "Lap trinh Python" (ID: 1).',
   '2026-01-10 09:00:00'),

  -- 2. UPDATE_SKILL
  (1, 'UPDATE_SKILL', 14, 9,
   'Nguyen Van Minh đã cập nhật thông tin kỹ năng "Computer Vision & OpenCV" (ID: 9). Thay đổi: {Mô tả: "cu" → "Nhan dien vat the, tracking, xu ly anh realtime"}.',
   '2026-01-15 10:00:00'),

  -- 3. ACTIVATE_SKILL
  (1, 'ACTIVATE_SKILL', 14, 12,
   'Nguyen Van Minh đã kích hoạt kỹ năng "Bao tri drone & thiet bi" (ID: 12).',
   '2026-01-16 09:00:00'),

  -- 4. DEACTIVATE_SKILL
  (1, 'DEACTIVATE_SKILL', 14, 12,
   'Nguyen Van Minh đã vô hiệu hóa kỹ năng "Bao tri drone & thiet bi" (ID: 12).',
   '2026-01-14 11:00:00'),

  -- 5. ASSIGN_SKILL: TL Drone gán skill cho Teacher Drone3
  (6, 'ASSIGN_SKILL', 14, 9,
   'Le Anh Khoa đã gán kỹ năng "Computer Vision & OpenCV" (SkillId: 9) cho Bui Van Hung (MemberId: 10).',
   '2026-02-01 09:00:00'),

  -- =====================================================
  -- entity_type=15: SUBJECT_SESSION (EntityId = SubjectSessionId)
  -- =====================================================
  -- 1. CREATE_SUBJECT_SESSION
  (1, 'CREATE_SUBJECT_SESSION', 15, 1,
   'Nguyen Van Minh đã tạo buổi học mẫu "Drone CB - B1: Ly thuyet & Quy dinh" (ID: 1) cho môn SUB-D01.',
   '2026-01-10 10:00:00'),

  -- 2. UPDATE_SUBJECT_SESSION
  (1, 'UPDATE_SUBJECT_SESSION', 15, 6,
   'Nguyen Van Minh đã cập nhật buổi học mẫu (ID: 6). Thay đổi: {Thời lượng: "1.5 hours" → "2 hours"; Tiêu đề: "Tello SDK B1" → "Tello SDK - B1: Ket noi & Lenh co ban"}.',
   '2026-01-20 11:00:00'),

  -- 3. DELETE_SUBJECT_SESSION
  (1, 'DELETE_SUBJECT_SESSION', 15, 99,
   'Nguyen Van Minh đã xóa buổi học mẫu (ID: 99) của môn SUB-D03.',
   '2026-01-18 14:00:00'),

  -- =====================================================
  -- entity_type=16: SUBJECT (EntityId = SubjectId)
  -- =====================================================
  -- 1. CREATE_SUBJECT
  (1, 'CREATE_SUBJECT', 16, 1,
   'Nguyen Van Minh đã tạo môn học "Co ban ve Drone" (Code: SUB-D01). TopicId: 1.',
   '2026-01-10 09:15:00'),

  -- 2. UPDATE_SUBJECT
  (1, 'UPDATE_SUBJECT', 16, 5,
   'Nguyen Van Minh đã cập nhật thông tin môn học "Drone va Computer Vision" (Code: SUB-D05). Thay đổi: {TopicId: 2 → 8; Mô tả: "cu" → "OpenCV + drone: nhan dien vat the, tracking mau sac, landing tu dong."}.',
   '2026-01-18 10:00:00'),

  -- 3. ACTIVATE_SUBJECT
  (1, 'ACTIVATE_SUBJECT', 16, 10,
   'Nguyen Van Minh đã kích hoạt môn học "Computer Vision cho Robot" (Code: SUB-A05).',
   '2026-01-12 09:00:00'),

  -- 4. DEACTIVATE_SUBJECT
  (1, 'DEACTIVATE_SUBJECT', 16, 10,
   'Nguyen Van Minh đã vô hiệu hóa môn học "Computer Vision cho Robot" (Code: SUB-A05).',
   '2026-01-11 15:00:00'),

  -- =====================================================
  -- entity_type=17: TASK_REPORT (EntityId = TaskReportId)
  -- =====================================================
  -- 1. CREATE_TASK_REPORT
  (8, 'CREATE_TASK_REPORT', 17, 1,
   'Vu Hoang Long đã tạo task report "Bao cao Drone CB S1 - Le Quy Don" (ID: 1) với 2 expense.',
   '2026-03-06 11:00:00'),

  (16, 'CREATE_TASK_REPORT', 17, 2,
   'Phan Van An đã tạo task report "Bao cao TA - Drone CB S1 - Le Quy Don" (ID: 2) với 1 expense.',
   '2026-03-06 11:30:00'),

  (8, 'CREATE_TASK_REPORT', 17, 3,
   'Vu Hoang Long đã tạo task report "Bao cao Drone CB S2 - Le Quy Don" (ID: 3) với 1 expense.',
   '2026-03-09 11:00:00'),

  (8, 'CREATE_TASK_REPORT', 17, 4,
   'Vu Hoang Long đã tạo task report "Bao cao Drone CB S3 - Le Quy Don" (ID: 4) với 1 expense.',
   '2026-03-12 11:00:00'),

  -- 2. UPDATE_TASK_REPORT: cập nhật task report sau khi expense bị reject
  (8, 'UPDATE_TASK_REPORT', 17, 3,
   'Vu Hoang Long đã cập nhật task report (ID: 3). Thay đổi: {Expense mua bang dinh: bo sung hoa don va nop lai}.',
   '2026-03-11 09:00:00'),

  -- 3. DELETE_TASK_REPORT (giả định xóa report nháp)
  (8, 'DELETE_TASK_REPORT', 17, 99,
   'Vu Hoang Long đã xóa task report (ID: 99) cùng 0 expense.',
   '2026-03-06 10:30:00'),

  -- =====================================================
  -- entity_type=18: TEAM (EntityId = TeamId)
  -- =====================================================
  -- 1. CREATE_TEAM
  (1, 'CREATE_TEAM', 18, 1,
   'Nguyen Van Minh đã tạo team (ID: 1, Name: ''Team Drone & UAV'', LeaderName: Le Anh Khoa (Id: 6)).',
   '2026-01-10 08:00:00'),

  (1, 'CREATE_TEAM', 18, 2,
   'Nguyen Van Minh đã tạo team (ID: 2, Name: ''Team Arm Bot'', LeaderName: Pham Thi Ngoc (Id: 7)).',
   '2026-01-10 08:10:00'),

  -- 2. UPDATE_TEAM (cập nhật topic team Drone thêm topic 9 - Python)
  (1, 'UPDATE_TEAM', 18, 1,
   'Nguyen Van Minh đã cập nhật team "Team Drone & UAV" (ID: 1). Thay đổi: {Topic thêm: TopicId 9 - Lap trinh Python}.',
   '2026-01-20 09:00:00'),

  -- 3. REMOVE_TEAM_MEMBERS: xóa thành viên khỏi team (test case)
  (1, 'REMOVE_TEAM_MEMBERS', 18, 1,
   'Nguyen Van Minh đã xóa thành viên Luu Van Em (ID: 20) khỏi team (TeamId: 1).',
   '2026-02-15 10:00:00'),

  -- 4. DELETE_TEAM (giả định xóa team test)
  (1, 'DELETE_TEAM', 18, 99,
   'Nguyen Van Minh đã xóa thành viên Test Member (ID: 99) khỏi team (TeamId: 99).',
   '2026-01-09 16:00:00'),

  -- =====================================================
  -- entity_type=19: TOPIC (EntityId = TopicId)
  -- =====================================================
  -- 1. CREATE_TOPIC
  (1, 'CREATE_TOPIC', 19, 1,
   'Nguyen Van Minh đã tạo topic "Drone & UAV" (ID: 1).',
   '2026-01-10 08:30:00'),

  -- 2. UPDATE_TOPIC
  (1, 'UPDATE_TOPIC', 19, 8,
   'Nguyen Van Minh đã cập nhật topic (ID: 8). Thay đổi: Tên chủ đề: "Xu ly anh" thành "Xu ly hinh anh". Mô tả: "Computer Vision" thành "Computer Vision, OpenCV ung dung trong robot va drone".',
   '2026-01-15 09:30:00'),

  -- 3. ACTIVATE_TOPIC
  (1, 'ACTIVATE_TOPIC', 19, 10,
   'Nguyen Van Minh đã kích hoạt topic "Thiet ke 3D" (ID: 10).',
   '2026-01-12 10:00:00'),

  -- 4. DEACTIVATE_TOPIC
  (1, 'DEACTIVATE_TOPIC', 19, 10,
   'Nguyen Van Minh đã vô hiệu hóa topic "Thiet ke 3D" (ID: 10). Liên kết bị ảnh hưởng: Subject: 0, Team: 0, EventSession: 0.',
   '2026-01-11 16:00:00'),

  -- 5. DELETE_TOPIC
  (1, 'DELETE_TOPIC', 19, 99,
   'Nguyen Van Minh đã xóa topic "Test Topic" (ID: 99).',
   '2026-01-09 15:00:00'),

  -- =====================================================
  -- entity_type=20: TRANSACTION (EntityId = TransactionId)
  -- =====================================================
  -- 1. CREATE_TRANSACTION: expense approved → transaction tạo
  (1, 'CREATE_TRANSACTION', 20, 1,
   'Nguyen Van Minh đã tạo transaction (ID: 1) - Chi phí: 150.000 VND cho "Van chuyen thiet bi drone S1". Wallet: Quy Team Drone & UAV.',
   '2026-03-07 09:00:00'),

  (1, 'CREATE_TRANSACTION', 20, 2,
   'Nguyen Van Minh đã tạo transaction (ID: 2) - Chi phí: 80.000 VND cho "Mua nuoc uong team S1". Wallet: Quy Team Drone & UAV.',
   '2026-03-07 09:05:00'),

  -- contribution transaction
  (8, 'CREATE_TRANSACTION', 20, 6,
   'Vu Hoang Long đã tạo transaction (ID: 6) - Đóng góp: 200.000 VND vào Quy Dong Gop Member tháng 3/2026.',
   '2026-03-01 08:00:00'),

  -- 2. UPDATE_TRANSACTION (giả định sửa mô tả transaction)
  (1, 'UPDATE_TRANSACTION', 20, 5,
   'Nguyen Van Minh đã cập nhật transaction (ID: 5). Thay đổi: {Mô tả: "Mua canh quat" → "Mua canh quat thay the cho DJI Tello bi hong sau S2"}.',
   '2026-03-10 14:05:00'),

  -- 3. APPROVE_TRANSACTION (expense approved → transaction được ghi nhận)
  (1, 'APPROVE_TRANSACTION', 20, 1,
   'Nguyen Van Minh đã phê duyệt transaction (ID: 1) - Expense 150.000 VND van chuyen S1. Wallet Quy Team Drone cập nhật.',
   '2026-03-07 09:01:00'),

  -- 4. REJECT_TRANSACTION (expense rejected → transaction không tạo)
  (1, 'REJECT_TRANSACTION', 20, 4,
   'Nguyen Van Minh đã từ chối transaction liên quan đến Expense (ID: 4) - 90.000 VND mua bang dinh. Lý do: thiếu hóa đơn hợp lệ.',
   '2026-03-10 10:00:00');
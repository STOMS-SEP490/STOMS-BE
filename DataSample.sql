-- =========================================================
--  STOMS - Sample Data Insert Script (v4)
--  Thay đổi so với v3:
--    - Bỏ INSERT transactions cũ (type / fund_total / approval_status)
--    - Thêm: wallets, transactions (mới), expenses, contributions
-- =========================================================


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
-- =========================
INSERT INTO users (email, password_hash, is_active, role_id) VALUES
  ('manager@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  1),
  ('equipmgr1@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  6),
  ('equipmgr2@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  6),
  ('pc1@fpt.edu.vn',            '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  3),
  ('pc2@fpt.edu.vn',            '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  3),
  ('tl.drone@fpt.edu.vn',       '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  2),
  ('tl.armbot@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  2),
  ('teacher.drone1@fpt.edu.vn', '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  4),
  ('teacher.drone2@fpt.edu.vn', '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  4),
  ('teacher.drone3@fpt.edu.vn', '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  4),
  ('teacher.drone4@fpt.edu.vn', '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  4),
  ('teacher.arm1@fpt.edu.vn',   '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  4),
  ('teacher.arm2@fpt.edu.vn',   '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  4),
  ('teacher.arm3@fpt.edu.vn',   '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  4),
  ('teacher.arm4@fpt.edu.vn',   '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  4),
  ('ta.drone1@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  5),
  ('ta.drone2@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  5),
  ('ta.drone3@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  5),
  ('ta.drone4@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  5),
  ('ta.drone5@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  5),
  ('ta.arm1@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  5),
  ('ta.arm2@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  5),
  ('ta.arm3@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  5),
  ('ta.arm4@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  5),
  ('ta.arm5@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  5);


-- =========================
-- C) TEAMS
-- =========================
INSERT INTO teams (team_name) VALUES
  ('Team Drone & UAV'),   -- team_id=1
  ('Team Arm Bot');       -- team_id=2


-- =========================
-- D) MEMBERS
-- member_id=1  : Nguyen Van Minh   (Manager,    user=1,  team=NULL)
-- member_id=2  : Le Anh Khoa       (TL Drone,   user=6,  team=1)
-- member_id=3  : Pham Thi Ngoc     (TL ArmBot,  user=7,  team=2)
-- member_id=4  : Nguyen Thi Hoa    (PC,         user=4,  team=NULL)
-- member_id=5  : Tran Minh Duc     (PC,         user=5,  team=NULL)
-- member_id=6..9  : Teacher Drone 1-4
-- member_id=10..13: Teacher ArmBot 1-4
-- member_id=14..18: TA Drone 1-5
-- member_id=19..23: TA ArmBot 1-5
-- =========================
INSERT INTO members (user_id, team_id, full_name, phone, address, cin, bank_code, bank_name, tax_number) VALUES
  -- member_id=1: Manager
  (1,  NULL, 'Nguyen Van Minh',    '0901000001', '1 Le Duan, Q1, TP.HCM',                   '079201000001', 'VCB',  'Vietcombank', NULL),
  (6,  1,    'Le Anh Khoa',        '0901111001', '12 Nguyen Van Cu, Q5, TP.HCM',            '079201010001', 'VCB',  'Vietcombank', NULL),
  (7,  2,    'Pham Thi Ngoc',      '0901111002', '34 Ly Thuong Kiet, Q10, TP.HCM',          '079201010002', 'TCB',  'Techcombank', NULL),
  (4,  NULL, 'Nguyen Thi Hoa',     '0901111003', '56 Tran Hung Dao, Q1, TP.HCM',            '079201010003', 'VCB',  'Vietcombank', NULL),
  (5,  NULL, 'Tran Minh Duc',      '0901111004', '78 Dinh Tien Hoang, BT, TP.HCM',          '079201010004', 'ACB',  'ACB',         NULL),
  (8,  1,    'Vu Hoang Long',      '0901111005', '90 Cach Mang Thang 8, Q3, TP.HCM',        '079201010005', 'MB',   'MB Bank',     '8201110001'),
  (9,  1,    'Dang Thi Mai',       '0901111006', '11 Hoang Dieu, Q4, TP.HCM',               '079201010006', 'BIDV', 'BIDV',        '8201110002'),
  (10, 1,    'Bui Van Hung',       '0901111007', '22 Phan Dang Luu, BT, TP.HCM',            '079201010007', 'VCB',  'Vietcombank', '8201110003'),
  (11, 1,    'Ngo Thi Lan',        '0901111008', '33 Truong Chinh, Tan Binh, TP.HCM',        '079201010008', 'TCB',  'Techcombank', '8201110004'),
  (12, 2,    'Trinh Van Nam',      '0901111009', '44 Le Van Sy, Q3, TP.HCM',                '079201010009', 'ACB',  'ACB',         '8201110005'),
  (13, 2,    'Hoang Thi Yen',      '0901111010', '55 Nguyen Dinh Chieu, Q3, TP.HCM',        '079201010010', 'VCB',  'Vietcombank', '8201110006'),
  (14, 2,    'Ly Minh Tuan',       '0901111011', '66 Vo Van Tan, Q3, TP.HCM',               '079201010011', 'MB',   'MB Bank',     '8201110007'),
  (15, 2,    'Cao Thi Diem',       '0901111012', '77 No Trang Long, BT, TP.HCM',            '079201010012', 'TCB',  'Techcombank', '8201110008'),
  (16, 1,    'Phan Van An',        '0901111013', '88 Dinh Bo Linh, BT, TP.HCM',             '079201010013', 'VCB',  'Vietcombank', NULL),
  (17, 1,    'Dinh Thi Bich',      '0901111014', '99 Bach Dang, Binh Thanh, TP.HCM',        '079201010014', 'ACB',  'ACB',         NULL),
  (18, 1,    'To Minh Cuong',      '0901111015', '10 Xo Viet Nghe Tinh, BT, TP.HCM',        '079201010015', 'BIDV', 'BIDV',        NULL),
  (19, 1,    'Nguyen Thi Dung',    '0901111016', '21 Phan Van Tri, GV, TP.HCM',             '079201010016', 'VCB',  'Vietcombank', NULL),
  (20, 1,    'Luu Van Em',         '0901111017', '32 Le Quang Dinh, BT, TP.HCM',            '079201010017', 'TCB',  'Techcombank', NULL),
  (21, 2,    'Mai Thi Phuong',     '0901111018', '43 Nguyen Xi, BT, TP.HCM',               '079201010018', 'MB',   'MB Bank',     NULL),
  (22, 2,    'Duong Van Quan',     '0901111019', '54 Bui Dinh Tuy, BT, TP.HCM',            '079201010019', 'VCB',  'Vietcombank', NULL),
  (23, 2,    'Huynh Thi Ry',       '0901111020', '65 Chu Van An, BT, TP.HCM',              '079201010020', 'ACB',  'ACB',         NULL),
  (24, 2,    'Tran Van Son',       '0901111021', '76 Ung Van Khiem, BT, TP.HCM',           '079201010021', 'TCB',  'Techcombank', NULL),
  (25, 2,    'Vo Thi Tam',         '0901111022', '87 Pham Van Dong, GV, TP.HCM',           '079201010022', 'VCB',  'Vietcombank', NULL);

-- TL Drone = member_id=2 (Le Anh Khoa), TL ArmBot = member_id=3 (Pham Thi Ngoc)
UPDATE teams SET leader_member_id = 2 WHERE team_id = 1;
UPDATE teams SET leader_member_id = 3 WHERE team_id = 2;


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
  ('Thiet ke 3D',          'Fusion 360, thiet ke phu kien drone va linh kien canh tay robot',     true);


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
  -- member_id=2: Le Anh Khoa (TL Drone)
  (2,  4,  true), (2,  5,  true), (2,  6,  true), (2,  13, true), (2,  14, true),
  -- member_id=3: Pham Thi Ngoc (TL ArmBot)
  (3,  7,  true), (3,  8,  true), (3,  3,  true), (3,  13, true), (3,  14, true),
  -- member_id=6..9: Teachers Drone
  (6,  1,  true), (6,  4,  true), (6,  9,  true), (6,  15, true),
  (7,  5,  true), (7,  6,  true), (7,  12, true), (7,  15, true),
  (8,  1,  true), (8,  9,  true), (8,  11, true), (8,  13, true),
  (9,  2,  true), (9,  10, true), (9,  15, true),
  -- member_id=10..13: Teachers ArmBot
  (10, 1,  true), (10, 7,  true), (10, 8,  true), (10, 13, true),
  (11, 3,  true), (11, 7,  true), (11, 9,  true), (11, 14, true),
  (12, 1,  true), (12, 2,  true), (12, 8,  true), (12, 15, true),
  (13, 3,  true), (13, 11, true), (13, 13, true),
  -- member_id=14..18: TAs Drone
  (14, 4,  true), (14, 6,  true), (14, 15, true),
  (15, 1,  true), (15, 4,  true), (15, 14, true),
  (16, 5,  true), (16, 12, true), (16, 15, true),
  (17, 6,  true), (17, 9,  true), (17, 14, true),
  (18, 2,  true), (18, 10, true), (18, 15, true),
  -- member_id=19..23: TAs ArmBot
  (19, 8,  true), (19, 1,  true), (19, 15, true),
  (20, 7,  true), (20, 2,  true), (20, 14, true),
  (21, 3,  true), (21, 9,  true), (21, 15, true),
  (22, 8,  true), (22, 11, true), (22, 14, true),
  (23, 1,  true), (23, 3,  true), (23, 15, true);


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
  ('SUB-A01', 'Gioi thieu Canh Tay Robot',  true, 'Cau truc DOF, cac loai khop, ung dung cong nghiep va giao duc.',                4),
  ('SUB-A02', 'Kinematics Co Ban',           true, 'Forward kinematics, Denavit-Hartenberg, tinh toan tu the end-effector.',         5),
  ('SUB-A03', 'Lap trinh Dobot Magician',   true, 'Dobot SDK Python, pick-and-place co ban, teaching mode.',                        4),
  ('SUB-A04', 'ROS cho Canh Tay Robot',     true, 'ROS nodes, MoveIt! planning, dieu khien canh tay qua ROS topics.',               6),
  ('SUB-A05', 'Computer Vision cho Robot',  true, 'OpenCV nhan dien vat the, tich hop camera voi canh tay robot.',                  8);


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
  ('EVT-DRONECON-2025', 'Drone Racing & Show 2025',  true, 'Cuoc thi drone racing va bieu dien doi hinh cho hoc sinh THPT toan TP.HCM.'),
  ('EVT-ARMBOT-2025',   'Robot Arm Challenge 2025',  true, 'Cuoc thi lap trinh canh tay robot: pick-and-place chinh xac nhat.'),
  ('EVT-STEMFEST-2025', 'STEM Festival 2025',        true, 'Le hoi STEM cuoi nam: trien lam drone va robot, trao giai sang tao.');


-- =========================
-- N) SUBJECT_SESSIONS
-- =========================
INSERT INTO subject_sessions (title, description, subject_id, duration, session_no) VALUES
  ('Drone CB - B1: Ly thuyet & Quy dinh',   'Nguyen ly bay, cau tao drone, quy dinh phap luat UAV tai VN',         1, '2 hours', 1),
  ('Drone CB - B2: Nhan biet linh kien',     'Thao lap, nhan biet ESC, motor, canh quat, pin LiPo',                 1, '2 hours', 2),
  ('Bay An Toan - B1: Khoi dong & Ha canh', 'Quy trinh preflight check, takeoff/landing trong san luoi',            2, '2 hours', 1),
  ('Bay An Toan - B2: Bay dieu khien tay',  'Dieu khien RC: hover, di chuyen 4 huong, xoay yaw',                    2, '2 hours', 2),
  ('Bay An Toan - B3: Mini thu thach',      'Bay qua chuong ngai vat trong san, mini competition',                   2, '2 hours', 3),
  ('Tello SDK - B1: Ket noi & Lenh co ban', 'Cai moi truong Python, ket noi WiFi Tello, takeoff/land/flip',          3, '2 hours', 1),
  ('Tello SDK - B2: Bay theo toa do',       'Lenh move_forward, rotate_cw, fly hinh vuong/tam giac',                3, '2 hours', 2),
  ('Tello SDK - B3: Du an bay tu dong',     'Hoc sinh lap trinh drone bay theo lo trinh tu chon',                    3, '2 hours', 3),
  ('ArmBot - B1: Gioi thieu DOF',           'Cac loai khop, DOF, ung dung thuc te trong cong nghiep',               6, '2 hours', 1),
  ('ArmBot - B2: Demo & Thao lap',          'Thao lap Dobot Magician, nhan biet cac bo phan',                       6, '2 hours', 2),
  ('Dobot SDK - B1: Teaching Mode',         'Cai SDK, ket noi Dobot, day vi tri bang teaching mode',                8, '2 hours', 1),
  ('Dobot SDK - B2: Pick-and-Place',        'Lap trinh Python gap vat tu vi tri A den B, loop tu dong',              8, '2 hours', 2),
  ('Dobot SDK - B3: Du an sort vat',        'Hoc sinh thiet ke bai toan sap xep vat theo mau sac',                  8, '2 hours', 3);


-- =========================
-- O) EVENT_SESSIONS
-- =========================
INSERT INTO event_sessions (title, description, event_id, duration, session_no) VALUES
  ('Drone Con - Khai mac',              'Gioi thieu luat thi dua drone racing, check-in doi thi',                1, '1 hour',  1),
  ('Drone Con - Vong loai',             'Cac doi dua drone qua cong, tinh gio vong loai',                       1, '3 hours', 2),
  ('Drone Con - Chung ket & Trao giai', 'Top 6 chung ket, bieu dien doi hinh drone show, trao giai',            1, '2 hours', 3),
  ('Robot Arm - Khai mac',              'Gioi thieu luat thi: gap vat theo mau, thoi gian, chinh xac',          2, '1 hour',  1),
  ('Robot Arm - Vong loai',             'Cac doi lap trinh canh tay robot hoan thanh thu thach gap vat',         2, '3 hours', 2),
  ('Robot Arm - Chung ket & Trao giai', 'Top 6 chung ket, trao giai nhat nhi ba va giai sang tao',               2, '2 hours', 3),
  ('STEM Fest - Trien lam Drone',       'Hoc sinh trung bay du an drone, demo bay tu dong',                     3, '2 hours', 1),
  ('STEM Fest - Trien lam Robot Arm',   'Hoc sinh trung bay canh tay robot, demo pick-and-place thong minh',    3, '2 hours', 2);


-- =========================
-- P) EVENT_SESSION_TOPICS & SKILLS
-- =========================
INSERT INTO event_session_topics (event_session_id, topic_id, is_active) VALUES
  (1, 1, true), (2, 1, true), (2, 2, true), (3, 1, true),
  (4, 4, true), (5, 4, true), (5, 6, true), (6, 4, true),
  (7, 1, true), (7, 2, true),
  (8, 4, true), (8, 6, true);

INSERT INTO event_session_skills (event_session_id, skill_id, is_active) VALUES
  (2, 6,  true), (2, 4,  true),
  (3, 6,  true), (3, 15, true),
  (5, 8,  true), (5, 1,  true),
  (6, 8,  true), (6, 13, true),
  (7, 4,  true), (7, 9,  true),
  (8, 8,  true), (8, 9,  true);


-- =========================
-- Q) CATEGORIES & EQUIPMENT
-- =========================
INSERT INTO categories (category_name, description) VALUES
  ('Drone & UAV',          'May bay khong nguoi lai phuc vu khoa hoc va su kien'),
  ('Canh tay Robot',       'Canh tay robot cong nghiep va giao duc'),
  ('Thiet bi Dien tu',     'Arduino, Raspberry Pi, cam bien va linh kien dien tu'),
  ('Phu kien Drone',       'Pin LiPo, canh quat, ESC, sac drone'),
  ('Thiet bi Trinh chieu', 'Man hinh, may chieu, smart TV cho phong hoc STEM');

INSERT INTO equipment (category_id, sponsored_by, equipment_name, equipment_code, handover_minute, status, description, img_link) VALUES
  (1, 'DJI Vietnam',      'DJI Tello EDU #1',           'EQ-TELLO-001', '10', 1, 'Drone DJI Tello EDU lap trinh Python SDK',          NULL),
  (1, 'DJI Vietnam',      'DJI Tello EDU #2',           'EQ-TELLO-002', '10', 1, 'Drone DJI Tello EDU - chiec so 2',                  NULL),
  (1, 'DJI Vietnam',      'DJI Tello EDU #3',           'EQ-TELLO-003', '10', 2, 'Dang cho muon khoa Drone Lap Trinh',                NULL),
  (1, 'DJI Vietnam',      'DJI Tello EDU #4',           'EQ-TELLO-004', '10', 1, 'Drone DJI Tello EDU - chiec so 4',                  NULL),
  (1, 'FSTEM Foundation', 'Drone dua Eachine E010 #1',  'EQ-RACE-001',  '10', 1, 'Drone dua mini cho hoc sinh moi hoc dieu khien tay', NULL),
  (1, 'FSTEM Foundation', 'Drone dua Eachine E010 #2',  'EQ-RACE-002',  '10', 5, 'Dang bao tri canh quat',                            NULL),
  (1, 'FSTEM Foundation', 'Drone dua Eachine E010 #3',  'EQ-RACE-003',  '10', 1, 'Drone dua mini - chiec so 3',                       NULL),
  (2, 'ABB Vietnam',      'Dobot Magician #1',           'EQ-DOBOT-001', '30', 1, 'Dobot Magician 4DOF, chinh xac 0.2mm',              NULL),
  (2, 'ABB Vietnam',      'Dobot Magician #2',           'EQ-DOBOT-002', '30', 1, 'Dobot Magician - chiec so 2',                       NULL),
  (2, 'ABB Vietnam',      'Dobot Magician #3',           'EQ-DOBOT-003', '30', 2, 'Dang cho muon demo su kien Robot Arm',              NULL),
  (2, 'ABB Vietnam',      'uArm Swift Pro #1',           'EQ-UARM-001',  '30', 1, 'Canh tay robot 4DOF uArm Swift Pro',                NULL),
  (2, 'ABB Vietnam',      'uArm Swift Pro #2',           'EQ-UARM-002',  '30', 1, 'uArm Swift Pro - chiec so 2',                       NULL),
  (3, 'FSTEM Foundation', 'Raspberry Pi 4B 8GB #1',      'EQ-RPI-001',   '15', 1, 'Raspberry Pi 4B 8GB, SD 64GB, case tan nhiet',      NULL),
  (3, 'FSTEM Foundation', 'Raspberry Pi 4B 8GB #2',      'EQ-RPI-002',   '15', 2, 'Dang duoc muon, sap den han tra',                   NULL),
  (3, 'FSTEM Foundation', 'Arduino Kit #1',               'EQ-ARD-001',   '10', 1, 'Arduino UNO R3 + cam bien 37 mon + breadboard',    NULL),
  (4, 'DJI Vietnam',      'Pin LiPo Tello 1100mAh #1',   'EQ-BAT-001',   '5',  1, 'Pin du phong cho DJI Tello EDU',                    NULL),
  (4, 'DJI Vietnam',      'Pin LiPo Tello 1100mAh #2',   'EQ-BAT-002',   '5',  1, 'Pin du phong Tello - chiec so 2',                   NULL),
  (4, 'DJI Vietnam',      'Sac da nang Tello (4 cong)',   'EQ-CHG-001',   '5',  1, 'Sac 4 pin Tello dong thoi',                         NULL),
  (5, 'Samsung Vietnam',  'Smart TV Samsung 65in #1',    'EQ-TV-001',    '10', 1, 'Smart TV 65 inch 4K phong hoc STEM A',              NULL),
  (5, 'Samsung Vietnam',  'Smart TV Samsung 65in #2',    'EQ-TV-002',    '10', 1, 'Smart TV 65 inch 4K phong hoc STEM B',              NULL);


-- =========================
-- R) REQUESTS
-- =========================
-- program_coordinator_id: PC1=member_id=4, PC2=member_id=5
-- approved_by_member_id: Manager=member_id=1
INSERT INTO requests (program_coordinator_id, subject_id, course_id, event_id, start_date, sessions_required,
                      request_code, request_name, customer_name, note, status,
                      approved_at, approved_by_member_id) VALUES
  (4, NULL, 1, NULL, '2025-03-03', 8,
   'REQ-2025-001', 'Drone Co Ban - THPT Le Quy Don',           'THPT Le Quy Don Q3',
   'Hoc sinh lop 10-11, chua co kinh nghiem fly drone.', 3,
   '2025-02-20 09:00:00', 1),
  (4, NULL, 2, NULL, '2025-03-17', 9,
   'REQ-2025-002', 'Drone Lap Trinh - THPT Nguyen Thi Minh Khai', 'THPT Nguyen Thi Minh Khai',
   'Hoc sinh chuyen Toan-Tin, da biet Python co ban.', 3,
   '2025-03-01 10:00:00', 1),
  (5, NULL, 3, NULL, '2025-03-10', 9,
   'REQ-2025-003', 'ArmBot CB - THPT Tran Dai Nghia',          'THPT Tran Dai Nghia',
   'Lop chuyen ly, muon hoc robot arm va kinematics.', 3,
   '2025-02-25 14:00:00', 1),
  (5, NULL, 4, NULL, '2025-04-07', 9,
   'REQ-2025-004', 'ArmBot NC - THPT Gia Dinh',                'THPT Gia Dinh',
   'Hoc sinh da hoc khoa co ban, muon len ROS va CV.', 3,
   '2025-03-20 09:00:00', 1),
  (4, NULL, 5, NULL, '2025-06-16', 5,
   'REQ-2025-005', 'STEM Summer Camp 2025',                    'Truong Quoc Te BIS',
   '40 hoc sinh, 5 ngay trai nghiem drone + robot arm.', 1,
   NULL, NULL),
  (4, NULL, NULL, 1, '2025-04-20', 1,
   'REQ-2025-006', 'Drone Racing & Show 2025',                 'FSTEM Internal Event',
   'To chuc thi drone racing noi bo.', 3,
   '2025-04-01 08:00:00', 1),
  (5, NULL, NULL, 2, '2025-04-20', 1,
   'REQ-2025-007', 'Robot Arm Challenge 2025',                 'FSTEM Internal Event',
   'To chuc thi lap trinh canh tay robot.', 3,
   '2025-04-01 08:00:00', 1),
  (4, NULL, 1, NULL, '2025-03-17', 6,
   'REQ-2025-008', 'Drone Co Ban - THPT Binh Thanh',           'THPT Binh Thanh',
   'Hoc sinh lop 10, can san thuc hanh drone trong nha.', 3,
   '2025-03-05 10:00:00', 1);


-- =========================
-- S) SESSIONS
-- =========================
INSERT INTO sessions (request_id, session_no, start_at, end_at, notes, status,
                      subject_session_id, teachers_required, tas_required, location, is_online) VALUES
  (1, 1, '2025-03-03 08:00:00', '2025-03-03 10:00:00', 'Buoi khai giang, gioi thieu drone',         9, 1,  1, 1, 'THPT Le Quy Don - Phong STEM 101',  false),
  (1, 2, '2025-03-06 08:00:00', '2025-03-06 10:00:00', 'Nhan biet linh kien, thao lap drone',       9, 2,  1, 1, 'THPT Le Quy Don - Phong STEM 101',  false),
  (1, 3, '2025-03-10 08:00:00', '2025-03-10 10:00:00', 'Preflight check, takeoff/landing',          9, 3,  1, 1, 'THPT Le Quy Don - San the duc',     false),
  (1, 4, '2025-03-13 08:00:00', '2025-03-13 10:00:00', 'Bay dieu khien tay, hover, 4 huong',        9, 4,  1, 1, 'THPT Le Quy Don - San the duc',     false),
  (1, 5, '2025-03-17 08:00:00', '2025-03-17 10:00:00', 'Mini thu thach bay qua cong',               6, 5,  1, 1, 'THPT Le Quy Don - San the duc',     false),
  (1, 6, '2025-03-20 08:00:00', '2025-03-20 10:00:00', 'Ket noi Python Tello, lenh co ban',         6, 6,  1, 1, 'THPT Le Quy Don - Phong STEM 101',  false),
  (1, 7, '2025-03-24 08:00:00', '2025-03-24 10:00:00', 'Bay theo toa do, ve hinh',                  1, 7,  1, 1, 'THPT Le Quy Don - Phong STEM 101',  false),
  (1, 8, '2025-03-27 08:00:00', '2025-03-27 10:00:00', 'Du an bay tu dong hoc sinh tu chon',        1, 8,  1, 2, 'THPT Le Quy Don - Phong STEM 101',  false),
  (2, 1, '2025-03-17 13:30:00', '2025-03-17 15:30:00', 'Ket noi Tello SDK, lenh co ban',            9, 6,  1, 1, 'THPT Nguyen Thi Minh Khai - Lab 203', false),
  (2, 2, '2025-03-24 13:30:00', '2025-03-24 15:30:00', 'Bay theo toa do, lap trinh vong lap',       6, 7,  1, 1, 'THPT Nguyen Thi Minh Khai - Lab 203', false),
  (2, 3, '2025-03-31 13:30:00', '2025-03-31 15:30:00', 'Du an drone tu dong cua hoc sinh',          1, 8,  1, 1, 'THPT Nguyen Thi Minh Khai - Lab 203', false),
  (3, 1, '2025-03-10 08:00:00', '2025-03-10 10:00:00', 'Gioi thieu canh tay robot, DOF',            9, 9,  1, 1, 'THPT Tran Dai Nghia - Phong Ly thuyet', false),
  (3, 2, '2025-03-13 08:00:00', '2025-03-13 10:00:00', 'Thao lap Dobot, nhan biet bo phan',         9, 10, 1, 1, 'THPT Tran Dai Nghia - Phong Ly thuyet', false),
  (3, 3, '2025-03-17 08:00:00', '2025-03-17 10:00:00', 'Lap trinh Dobot teaching mode',             6, 11, 1, 1, 'THPT Tran Dai Nghia - Phong Thuc hanh', false),
  (4, 1, '2025-04-07 08:00:00', '2025-04-07 10:00:00', 'Dobot pick-and-place Python SDK',           6, 12, 1, 1, 'THPT Gia Dinh - Phong Thuc hanh', false),
  (4, 2, '2025-04-10 08:00:00', '2025-04-10 10:00:00', 'ROS nodes, topic pub/sub cho arm',          1, 13, 1, 1, 'THPT Gia Dinh - Phong Thuc hanh', false),
  (4, 3, '2025-04-14 08:00:00', '2025-04-14 10:00:00', 'Du an tich hop CV + canh tay robot',        1, 13, 1, 1, 'THPT Gia Dinh - Phong Thuc hanh', false),
  (6, 1, '2025-04-20 07:00:00', '2025-04-20 18:00:00', 'Thi drone racing & show ca ngay',           6, NULL, 2, 2, 'FSTEM HQ - San ngoai troi',     false),
  (7, 1, '2025-04-20 07:00:00', '2025-04-20 18:00:00', 'Thi robot arm ca ngay',                     6, NULL, 2, 2, 'FSTEM HQ - Hoi truong lon',      false),
  (8, 1, '2025-03-17 08:00:00', '2025-03-17 10:00:00', 'Buoi khai giang Drone CB tai Binh Thanh',   1, 1,  1, 1, 'THPT Binh Thanh - Phong Tin hoc 101', false),
  (8, 2, '2025-03-20 08:00:00', '2025-03-20 10:00:00', 'Nhan biet linh kien drone',                 1, 2,  1, 1, 'THPT Binh Thanh - Phong Tin hoc 101', false),
  (8, 3, '2025-03-24 08:00:00', '2025-03-24 10:00:00', 'Bay an toan trong nha',                     1, 3,  1, 1, 'THPT Binh Thanh - San tap',          false);


-- =========================
-- T) TEAM_SESSIONS
-- =========================
INSERT INTO team_sessions (team_id, session_id, teachers_required, tas_required) VALUES
  (1,  1,  1, 1), (1,  2,  1, 1), (1,  3,  1, 1), (1,  4,  1, 1),
  (1,  5,  1, 1), (1,  6,  1, 1), (1,  7,  1, 1), (1,  8,  1, 2),
  (1,  9,  1, 1), (1,  10, 1, 1), (1,  11, 1, 1),
  (1,  18, 2, 2), (1,  20, 1, 1), (1,  21, 1, 1), (1,  22, 1, 1),
  (2,  12, 1, 1), (2,  13, 1, 1), (2,  14, 1, 1),
  (2,  15, 1, 1), (2,  16, 1, 1), (2,  17, 1, 1),
  (2,  19, 2, 2);


-- =========================
-- U) ASSIGNMENTS
-- =========================
-- assigned_by_member_id: TL Drone=2, TL ArmBot=3
-- approved_by_member_id: TL Drone=2, TL ArmBot=3 (assignments duoc TL duyet, khac voi expenses)
-- staff_member_id: Teacher Drone 6-9, TA Drone 14-18, Teacher ArmBot 10-13, TA ArmBot 19-23
INSERT INTO assignments (session_id, staff_member_id, staff_role, status, assigned_by_member_id, assigned_at, approved_by_member_id, approved_at, reason) VALUES
  -- Sessions 1-4: Teacher=Vu Hoang Long(6), TA=Phan Van An(14)
  (1,  6,  'teacher', 2, 2, '2025-02-21 09:00:00', 2, '2025-02-22 08:00:00', NULL),
  (1,  14, 'ta',      2, 2, '2025-02-21 09:05:00', 2, '2025-02-22 08:05:00', NULL),
  (2,  6,  'teacher', 2, 2, '2025-02-21 09:00:00', 2, '2025-02-22 08:00:00', NULL),
  (2,  14, 'ta',      2, 2, '2025-02-21 09:05:00', 2, '2025-02-22 08:05:00', NULL),
  (3,  6,  'teacher', 2, 2, '2025-02-21 09:00:00', 2, '2025-02-22 08:00:00', NULL),
  (3,  14, 'ta',      2, 2, '2025-02-21 09:05:00', 2, '2025-02-22 08:05:00', NULL),
  (4,  6,  'teacher', 2, 2, '2025-02-21 09:00:00', 2, '2025-02-22 08:00:00', NULL),
  (4,  14, 'ta',      2, 2, '2025-02-21 09:05:00', 2, '2025-02-22 08:05:00', NULL),
  -- Sessions 5-6: Teacher=Dang Thi Mai(7), TA=Dinh Thi Bich(15)
  (5,  7,  'teacher', 2, 2, '2025-03-10 10:00:00', 2, '2025-03-11 08:00:00', NULL),
  (5,  15, 'ta',      2, 2, '2025-03-10 10:05:00', 2, '2025-03-11 08:05:00', NULL),
  (6,  7,  'teacher', 2, 2, '2025-03-10 10:00:00', 2, '2025-03-11 08:00:00', NULL),
  (6,  15, 'ta',      2, 2, '2025-03-10 10:05:00', 2, '2025-03-11 08:05:00', NULL),
  -- Sessions 7-8: Teacher=Bui Van Hung(8), TA=To Minh Cuong(16), Nguyen Thi Dung(17) PENDING
  (7,  8,  'teacher', 1, 2, '2025-03-17 09:00:00', NULL, NULL, NULL),
  (7,  16, 'ta',      1, 2, '2025-03-17 09:05:00', NULL, NULL, NULL),
  (8,  8,  'teacher', 1, 2, '2025-03-17 09:00:00', NULL, NULL, NULL),
  (8,  16, 'ta',      1, 2, '2025-03-17 09:05:00', NULL, NULL, NULL),
  (8,  17, 'ta',      1, 2, '2025-03-17 09:10:00', NULL, NULL, NULL),
  -- Sessions 9-10 REQ-002: Teacher=Vu Hoang Long(6), TA=Phan Van An(14)
  (9,  6,  'teacher', 2, 2, '2025-03-10 14:00:00', 2, '2025-03-11 09:00:00', NULL),
  (9,  14, 'ta',      2, 2, '2025-03-10 14:05:00', 2, '2025-03-11 09:05:00', NULL),
  (10, 7,  'teacher', 2, 2, '2025-03-10 14:00:00', 2, '2025-03-11 09:00:00', NULL),
  (10, 15, 'ta',      2, 2, '2025-03-10 14:05:00', 2, '2025-03-11 09:05:00', NULL),
  -- Session 11: Teacher PENDING, TA REJECTED (Luu Van Em=18)
  (11, 9,  'teacher', 1, 2, '2025-03-17 10:00:00', NULL, NULL, NULL),
  (11, 18, 'ta',      3, 2, '2025-03-17 10:05:00', NULL, NULL, 'TA Luu Van Em ban thi hoc ky, khong the tham gia buoi nay'),
  -- Sessions 12-14 REQ-003: Teacher=Trinh Van Nam(10), TA=Mai Thi Phuong(19)
  (12, 10, 'teacher', 2, 3, '2025-02-26 09:00:00', 3, '2025-02-27 08:00:00', NULL),
  (12, 19, 'ta',      2, 3, '2025-02-26 09:05:00', 3, '2025-02-27 08:05:00', NULL),
  (13, 10, 'teacher', 2, 3, '2025-02-26 09:00:00', 3, '2025-02-27 08:00:00', NULL),
  (13, 19, 'ta',      2, 3, '2025-02-26 09:05:00', 3, '2025-02-27 08:05:00', NULL),
  (14, 10, 'teacher', 2, 3, '2025-02-26 09:00:00', 3, '2025-02-27 08:00:00', NULL),
  (14, 19, 'ta',      2, 3, '2025-02-26 09:05:00', 3, '2025-02-27 08:05:00', NULL),
  -- Sessions 15-16 REQ-004: Teacher=Hoang Thi Yen(11), TA=Duong Van Quan(20)
  (15, 11, 'teacher', 2, 3, '2025-03-25 09:00:00', 3, '2025-03-26 08:00:00', NULL),
  (15, 20, 'ta',      2, 3, '2025-03-25 09:05:00', 3, '2025-03-26 08:05:00', NULL),
  (16, 11, 'teacher', 2, 3, '2025-03-25 09:00:00', 3, '2025-03-26 08:00:00', NULL),
  (16, 20, 'ta',      2, 3, '2025-03-25 09:05:00', 3, '2025-03-26 08:05:00', NULL),
  -- Session 17 REQ-004: Teacher=Ly Minh Tuan(12), TA=Huynh Thi Ry(21) PENDING
  (17, 12, 'teacher', 1, 3, '2025-03-31 09:00:00', NULL, NULL, NULL),
  (17, 21, 'ta',      1, 3, '2025-03-31 09:05:00', NULL, NULL, NULL),
  -- Session 18 Drone Event: 2 Teacher + 2 TA
  (18, 6,  'teacher', 2, 2, '2025-04-10 09:00:00', 2, '2025-04-11 08:00:00', NULL),
  (18, 7,  'teacher', 2, 2, '2025-04-10 09:05:00', 2, '2025-04-11 08:05:00', NULL),
  (18, 14, 'ta',      2, 2, '2025-04-10 09:10:00', 2, '2025-04-11 08:10:00', NULL),
  (18, 15, 'ta',      2, 2, '2025-04-10 09:15:00', 2, '2025-04-11 08:15:00', NULL),
  -- Session 19 ArmBot Event: 2 Teacher + 2 TA
  (19, 10, 'teacher', 2, 3, '2025-04-10 09:00:00', 3, '2025-04-11 08:00:00', NULL),
  (19, 11, 'teacher', 2, 3, '2025-04-10 09:05:00', 3, '2025-04-11 08:05:00', NULL),
  (19, 19, 'ta',      2, 3, '2025-04-10 09:10:00', 3, '2025-04-11 08:10:00', NULL),
  (19, 20, 'ta',      2, 3, '2025-04-10 09:15:00', 3, '2025-04-11 08:15:00', NULL);


-- =========================
-- V) ATTENDANCE
-- =========================
-- member_id: Teacher Drone=6,7 | TA Drone=14,15 | Teacher ArmBot=10,11 | TA ArmBot=19,20
-- attendance_by_member_id: TL Drone=2, TL ArmBot=3
INSERT INTO attendance (member_id, session_id, checkin_at, checkout_at, attendance_by_member_id, note) VALUES
  (6,  1, '2025-03-03 07:55:00', '2025-03-03 10:05:00', 2, 'Dung gio'),
  (14, 1, '2025-03-03 07:58:00', '2025-03-03 10:02:00', 2, 'Dung gio'),
  (6,  2, '2025-03-06 08:00:00', '2025-03-06 10:00:00', 2, NULL),
  (14, 2, '2025-03-06 08:10:00', '2025-03-06 10:00:00', 2, 'Tre 10 phut'),
  (6,  3, '2025-03-10 07:57:00', '2025-03-10 10:03:00', 2, NULL),
  (14, 3, '2025-03-10 08:00:00', '2025-03-10 10:00:00', 2, NULL),
  (6,  4, '2025-03-13 07:58:00', '2025-03-13 10:02:00', 2, NULL),
  (14, 4, '2025-03-13 08:00:00', '2025-03-13 10:00:00', 2, NULL),
  (7,  5, '2025-03-17 07:55:00', '2025-03-17 10:05:00', 2, NULL),
  (15, 5, '2025-03-17 08:00:00', '2025-03-17 10:00:00', 2, NULL),
  (7,  6, '2025-03-20 07:58:00', '2025-03-20 10:02:00', 2, NULL),
  (15, 6, '2025-03-20 08:00:00', '2025-03-20 10:00:00', 2, NULL),
  (6,  9, '2025-03-17 13:28:00', '2025-03-17 15:32:00', 2, NULL),
  (14, 9, '2025-03-17 13:30:00', '2025-03-17 15:30:00', 2, NULL),
  (7,  10, '2025-03-24 13:27:00', '2025-03-24 15:33:00', 2, NULL),
  (15, 10, '2025-03-24 13:30:00', '2025-03-24 15:30:00', 2, NULL),
  (10, 12, '2025-03-10 07:56:00', '2025-03-10 10:04:00', 3, 'Dung gio'),
  (19, 12, '2025-03-10 08:00:00', '2025-03-10 10:00:00', 3, 'Dung gio'),
  (10, 13, '2025-03-13 07:59:00', '2025-03-13 10:01:00', 3, NULL),
  (19, 13, '2025-03-13 08:05:00', '2025-03-13 10:00:00', 3, 'Tre 5 phut'),
  (10, 14, '2025-03-17 07:57:00', '2025-03-17 10:03:00', 3, NULL),
  (19, 14, '2025-03-17 08:00:00', '2025-03-17 10:00:00', 3, NULL),
  (11, 15, '2025-04-07 07:58:00', '2025-04-07 10:02:00', 3, NULL),
  (20, 15, '2025-04-07 08:00:00', '2025-04-07 10:00:00', 3, NULL),
  (11, 16, '2025-04-10 07:55:00', '2025-04-10 10:05:00', 3, NULL),
  (20, 16, '2025-04-10 08:00:00', '2025-04-10 10:00:00', 3, NULL);


-- =========================
-- W) RESERVATIONS & EQUIPMENT_RESERVATIONS
-- created_by_member_id: PC1=4 (Nguyen Thi Hoa), PC2=5 (Tran Minh Duc)
-- =========================
INSERT INTO reservations (created_by_member_id, start_at, end_at) VALUES
  (4, '2025-03-03 07:30:00', '2025-03-03 10:30:00'),
  (4, '2025-03-06 07:30:00', '2025-03-06 10:30:00'),
  (4, '2025-03-10 07:30:00', '2025-03-10 10:30:00'),
  (4, '2025-03-13 07:30:00', '2025-03-13 10:30:00'),
  (4, '2025-03-17 07:30:00', '2025-03-17 10:30:00'),
  (4, '2025-03-17 13:00:00', '2025-03-17 16:00:00'),
  (5, '2025-04-07 07:30:00', '2025-04-07 10:30:00'),
  (4, '2025-04-20 06:30:00', '2025-04-20 18:30:00');

INSERT INTO equipment_reservations (reservation_id, equipment_id, is_temporarily_cancelled) VALUES
  (1, 1, false), (1, 2, false),
  (2, 1, false), (2, 2, false),
  (3, 1, false), (3, 8, false),
  (4, 1, false), (4, 8, false),
  (5, 1, false), (5, 8, false),
  (6, 1, false), (6, 2, false),
  (7, 8, false), (7, 9, false),
  (8, 1, false), (8, 2, false), (8, 4, false),
  (8, 8, false), (8, 9, false), (8, 11, false);


-- =========================
-- X) BORROWINGS & EQUIPMENT_BORROWINGS
-- borrowed_by: Teacher Drone 1=6, Teacher ArmBot 1=10, Teacher Drone 3=8
-- lent_by:     TL Drone=2, TL ArmBot=3
-- received_by: TL Drone=2
-- =========================
INSERT INTO borrowings (status, description, note, borrowed_by_member_id, lent_by_member_id, returned_due_date) VALUES
  (3, 'Muon Tello EDU #3 cho khoa Drone CB REQ-001',   'Tra dung han, tinh trang tot',           6,  2, '2025-03-20 17:00:00'),
  (1, 'Muon Dobot #3 cho su kien Robot Arm Challenge', 'GV Trinh Van Nam muon cho demo su kien', 10, 3, '2025-04-25 17:00:00'),
  (4, 'Muon Raspberry Pi #2 cho du an CV drone',       'Qua han 2 ngay, da nhac nho',            8,  2, '2025-03-28 17:00:00');

INSERT INTO equipment_borrowings (borrowing_id, equipment_id, status, checkout_at, checkin_at, received_by_member_id) VALUES
  (1, 3,  2, '2025-03-03 07:00:00', '2025-03-18 17:00:00', 2),
  (2, 10, 1, '2025-04-19 09:00:00', NULL,                  NULL),
  (3, 14, 1, '2025-03-25 14:00:00', NULL,                  NULL);


-- =========================
-- Y) CONTRACTS & TASK_REPORTS
-- contracts created_by: TL Drone=2, TL ArmBot=3
-- task_reports member_id: Teacher Drone 1=6, Teacher ArmBot 1=10
-- =========================
INSERT INTO contracts (created_by_member_id, session_id, amount, contract_code, is_paid) VALUES
  (2, 1,  3000000, 'CTR-2025-001-S1', true),
  (2, 2,  3000000, 'CTR-2025-001-S2', true),
  (2, 3,  3000000, 'CTR-2025-001-S3', true),
  (2, 4,  3000000, 'CTR-2025-001-S4', true),
  (2, 5,  3000000, 'CTR-2025-001-S5', true),
  (2, 6,  3000000, 'CTR-2025-001-S6', true),
  (2, 9,  3500000, 'CTR-2025-002-S1', true),
  (2, 10, 3500000, 'CTR-2025-002-S2', true),
  (3, 12, 3500000, 'CTR-2025-003-S1', true),
  (3, 13, 3500000, 'CTR-2025-003-S2', true),
  (3, 14, 3500000, 'CTR-2025-003-S3', true),
  (3, 15, 4000000, 'CTR-2025-004-S1', true),
  (3, 16, 4000000, 'CTR-2025-004-S2', true);

INSERT INTO task_reports (member_id, request_id, session_id, title, description, start_at, end_at) VALUES
  (6,  1, 1,  'Bao cao Drone CB S1 - Le Quy Don',      'Hoc sinh hung thu, nam duoc ly thuyet bay va quy dinh UAV', '2025-03-03 08:00:00', '2025-03-03 10:00:00'),
  (6,  1, 2,  'Bao cao Drone CB S2 - Le Quy Don',      'Hoc sinh thao lap thanh thao, 1 ban lam gay canh quat',    '2025-03-06 08:00:00', '2025-03-06 10:00:00'),
  (6,  1, 3,  'Bao cao Drone CB S3 - Le Quy Don',      'Tat ca hoc sinh thuc hien takeoff/landing thanh cong',     '2025-03-10 08:00:00', '2025-03-10 10:00:00'),
  (10, 3, 12, 'Bao cao ArmBot CB S1 - Tran Dai Nghia', 'Hoc sinh nam DOF, phan biet duoc cac loai khop robot',     '2025-03-10 08:00:00', '2025-03-10 10:00:00'),
  (10, 3, 13, 'Bao cao ArmBot CB S2 - Tran Dai Nghia', 'Thao lap Dobot tot, can them thoi gian nhan biet wire',    '2025-03-13 08:00:00', '2025-03-13 10:00:00');


-- =========================================================
-- Y2) WALLETS
-- Manager (member_id=1) tao quy chung va quy dong gop
-- TL Drone (member_id=2) tao Quy Team Drone
-- TL ArmBot (member_id=3) tao Quy Team ArmBot
-- =========================================================
INSERT INTO wallets (member_id, wallet_name, balance, description) VALUES
  (1, 'Quy Chung He Thong',   0, 'Quy chinh cua to chuc, ghi nhan toan bo thu chi'),
  (1, 'Quy Dong Gop Member',  0, 'Nhan cac khoan dong gop tu thanh vien'),
  (2, 'Quy Team Drone & UAV', 0, 'Quan ly chi phi hoat dong Team Drone & UAV'),
  (3, 'Quy Team Arm Bot',     0, 'Quan ly chi phi hoat dong Team Arm Bot');


-- =========================================================
-- Y3) TRANSACTIONS
-- transactiontype: 1=EXPENSE, 2=CONTRIBUTION
-- created_by: nguoi khai bao chi phi hoac dong gop
--
-- EXPENSE: manager duyet expense → transaction duoc tao
-- CONTRIBUTION: member dong gop → transaction tao ngay, khong can duyet
-- =========================================================
INSERT INTO transactions (wallet_id, amount, transactiontype, description, transaction_date, created_by) VALUES
  -- === EXPENSE transactions (type=1) ===
  -- transaction_id=1: GV Vu Hoang Long(6) van chuyen thiet bi S1
  (3, 150000, 1, 'Tien van chuyen thiet bi drone den THPT Le Quy Don - S1',    '2025-03-04 09:00:00', 6),
  -- transaction_id=2: GV Vu Hoang Long(6) mua nuoc cho team S1
  (3,  80000, 1, 'Mua nuoc uong cho team buoi day S1 tai Le Quy Don',           '2025-03-04 09:05:00', 6),
  -- transaction_id=3: TA Phan Van An(14) in tai lieu S1
  (3, 120000, 1, 'In tai lieu handout cho hoc sinh buoi Drone CB S1',           '2025-03-04 09:10:00', 14),
  -- transaction_id=4: GV Vu Hoang Long(6) van chuyen thiet bi S3
  (3, 150000, 1, 'Tien van chuyen thiet bi drone den THPT Le Quy Don - S3',    '2025-03-11 09:00:00', 6),
  -- transaction_id=5: GV Trinh Van Nam(10) van chuyen Dobot ArmBot S1
  (4, 200000, 1, 'Tien van chuyen Dobot Magician den THPT Tran Dai Nghia - S1','2025-03-11 10:00:00', 10),
  -- transaction_id=6: GV Trinh Van Nam(10) mua nuoc ArmBot S2
  (4,  60000, 1, 'Mua nuoc uong cho team buoi ArmBot CB S2',                   '2025-03-14 10:00:00', 10),
  -- transaction_id=7: TL Drone(2) mua canh quat thay the (APPROVED)
  (3, 800000, 1, 'Mua canh quat thay the cho DJI Tello bi hong sau S2',        '2025-03-08 14:00:00', 2),

  -- === CONTRIBUTION transactions (type=2) ===
  -- transaction_id=8: Vu Hoang Long(6) dong gop
  (2, 200000, 2, 'Dong gop quy thang 3/2025 - Vu Hoang Long',  '2025-03-01 08:00:00', 6),
  -- transaction_id=9: Trinh Van Nam(10) dong gop
  (2, 200000, 2, 'Dong gop quy thang 3/2025 - Trinh Van Nam',  '2025-03-01 09:00:00', 10),
  -- transaction_id=10: Dang Thi Mai(7) dong gop
  (2, 200000, 2, 'Dong gop quy thang 3/2025 - Dang Thi Mai',   '2025-03-01 09:30:00', 7),
  -- transaction_id=11: Hoang Thi Yen(11) dong gop
  (2, 200000, 2, 'Dong gop quy thang 3/2025 - Hoang Thi Yen',  '2025-03-01 10:00:00', 11);


-- =========================================================
-- Y4) EXPENSES
-- status: 1=PENDING, 2=APPROVED, 3=REJECTED
-- approved_by_member_id: CHI LA MANAGER (member_id=1)
--
-- Flow: member tao expense trong task_report → manager duyet → transaction duoc tao
-- Expense APPROVED: co transaction_id
-- Expense PENDING / REJECTED: transaction_id = NULL
-- =========================================================
INSERT INTO expenses (task_report_id, transaction_id, amount, description, payment_img,
                      approved_by_member_id, approved_at, reject_reason, status) VALUES
  -- task_report 1 (GV Vu Hoang Long, Drone CB S1): 3 khoan, tat ca duoc duyet
  (1, 1, 150000, 'Tien van chuyen thiet bi drone den THPT Le Quy Don S1',  NULL, 1, '2025-03-04 09:00:00', NULL, 2),
  (1, 2,  80000, 'Mua nuoc uong cho team buoi day S1',                       NULL, 1, '2025-03-04 09:05:00', NULL, 2),
  (1, 3, 120000, 'In tai lieu handout cho hoc sinh buoi Drone CB S1',        NULL, 1, '2025-03-04 09:10:00', NULL, 2),

  -- task_report 2 (GV Vu Hoang Long, Drone CB S2): 1 expense PENDING (chua duyet)
  (2, NULL, 90000, 'Mua bang dinh de dan so do drone len bang', NULL, NULL, NULL, NULL, 1),

  -- task_report 3 (GV Vu Hoang Long, Drone CB S3): 1 expense APPROVED
  (3, 4, 150000, 'Tien van chuyen thiet bi drone den THPT Le Quy Don S3',  NULL, 1, '2025-03-11 09:00:00', NULL, 2),

  -- task_report 4 (GV Trinh Van Nam, ArmBot CB S1): 1 expense APPROVED
  (4, 5, 200000, 'Tien van chuyen Dobot Magician den THPT Tran Dai Nghia', NULL, 1, '2025-03-11 10:00:00', NULL, 2),

  -- task_report 5 (GV Trinh Van Nam, ArmBot CB S2): 1 APPROVED + 1 REJECTED
  (5, 6,  60000, 'Mua nuoc uong cho team buoi ArmBot CB S2',                NULL, 1, '2025-03-14 10:00:00', NULL, 2),
  (5, NULL, 350000, 'Mua them day cap USB cho Dobot (chua co hoa don)',      NULL, 1, '2025-03-14 10:05:00', 'Khoan chi nay can kem hoa don hop le, vui long bo sung', 3),

  -- Khong gan task_report: TL Drone(2) mua canh quat thay the -> APPROVED
  (NULL, 7, 800000, 'Mua canh quat thay the cho DJI Tello bi hong sau S2',  NULL, 1, '2025-03-08 14:00:00', NULL, 2),

  -- PENDING khong co task_report: TA Dinh Thi Bich(15) gui yeu cau
  (NULL, NULL, 500000, 'In tai lieu 35 bo cho toan khoa Drone CB', NULL, NULL, NULL, NULL, 1);


-- =========================================================
-- Y5) CONTRIBUTIONS
-- member dong gop -> transaction tao ngay, khong can duyet
-- =========================================================
INSERT INTO contributions (member_id, transaction_id, amount, description, payment_img) VALUES
  (6,  8,  200000, 'Dong gop quy thang 3/2025', NULL),  -- Vu Hoang Long
  (10, 9,  200000, 'Dong gop quy thang 3/2025', NULL),  -- Trinh Van Nam
  (7,  10, 200000, 'Dong gop quy thang 3/2025', NULL),  -- Dang Thi Mai
  (11, 11, 200000, 'Dong gop quy thang 3/2025', NULL);  -- Hoang Thi Yen


-- =========================
-- Z) NOTIFICATIONS
-- member_id: manager=1, TL Drone=2, TL ArmBot=3, PC1=4, PC2=5
--   Teacher Drone: 6,7,8,9 | TA Drone: 14,15,16,17,18
--   Teacher ArmBot: 10,11,12,13 | TA ArmBot: 19,20,21,22,23
-- =========================
INSERT INTO notifications (member_id, type, title, message, created_at, read_at) VALUES
  (6,  'ASSIGNMENT', 'Ban duoc phan cong day buoi hoc',
   'TL Le Anh Khoa da phan cong ban day buoi 1-4 khoa Drone Co Ban tai THPT Le Quy Don (03-13/03/2025). Vui long xac nhan.',
   '2025-02-21 09:00:00', '2025-02-21 09:30:00'),
  (14, 'ASSIGNMENT', 'Ban duoc phan cong lam TA',
   'TL Le Anh Khoa da phan cong ban lam TA buoi 1-4 khoa Drone Co Ban tai THPT Le Quy Don. Vui long xac nhan trong 24h.',
   '2025-02-21 09:05:00', '2025-02-21 10:00:00'),
  (6,  'ASSIGNMENT', 'Phan cong cua ban da duoc duyet',
   'Phan cong day buoi 1-4 khoa Drone CB - THPT Le Quy Don da duoc phe duyet chinh thuc tu 03/03/2025.',
   '2025-02-22 08:00:00', '2025-02-22 08:30:00'),
  (18, 'ASSIGNMENT', 'Phan cong TA cua ban bi tu choi',
   'Phan cong lam TA buoi 3 khoa Drone Lap Trinh (REQ-002) bi tu choi. Ly do: TA Luu Van Em ban thi hoc ky.',
   '2025-03-17 10:10:00', NULL),
  (10, 'ASSIGNMENT', 'Ban duoc phan cong day buoi hoc',
   'TL Pham Thi Ngoc da phan cong ban day buoi 1-3 khoa ArmBot CB tai THPT Tran Dai Nghia (10-17/03/2025).',
   '2025-02-26 09:00:00', '2025-02-26 09:30:00'),
  (10, 'ASSIGNMENT', 'Phan cong cua ban da duoc duyet',
   'Phan cong day 3 buoi ArmBot CB - THPT Tran Dai Nghia da duoc phe duyet chinh thuc tu 10/03/2025.',
   '2025-02-27 08:00:00', '2025-02-27 08:30:00'),
  (6,  'BORROWING', 'Tao phieu muon thiet bi thanh cong',
   'Phieu muon: DJI Tello EDU #3 (EQ-TELLO-003). Nguoi cho muon: TL Le Anh Khoa. Han tra: 20/03/2025.',
   '2025-03-02 15:00:00', '2025-03-02 15:30:00'),
  (8,  'BORROWING', 'Nhac nho: Thiet bi Raspberry Pi qua han tra',
   'Raspberry Pi 4B #2 (EQ-RPI-002) cua ban da qua han tra 2 ngay (han: 28/03/2025). Vui long lien he TL.',
   '2025-03-30 08:00:00', NULL),
  (4,  'REQUEST', 'Tao yeu cau thanh cong',
   'Yeu cau REQ-2025-001 Drone Co Ban - THPT Le Quy Don da gui thanh cong, dang cho phe duyet.',
   '2025-02-18 09:00:00', '2025-02-18 09:10:00'),
  (2,  'REQUEST', 'Yeu cau duoc duyet - can phan cong',
   'REQ-2025-001 Drone CB - THPT Le Quy Don da duoc phe duyet. Vui long phan cong GV va TA cho 8 buoi hoc.',
   '2025-02-20 09:00:00', '2025-02-20 09:30:00'),
  (5,  'REQUEST', 'Tao yeu cau thanh cong',
   'Yeu cau REQ-2025-003 ArmBot CB - THPT Tran Dai Nghia da gui thanh cong, dang cho phe duyet.',
   '2025-02-23 10:00:00', '2025-02-23 10:05:00'),
  (2,  'SESSION', 'Canh bao: Xung dot lich session can xu ly',
   'Session 1 REQ-2025-008 (THPT Binh Thanh, 17/03 08:00-10:00) trung thoi gian voi session 5 REQ-2025-001 (da ASSIGNED). Vui long xu ly.',
   '2025-03-06 09:00:00', NULL),
  (4,  'SESSION', 'Thong tin buoi hoc REQ-001 S7 da cap nhat',
   'PC Nguyen Thi Hoa cap nhat buoi 7 REQ-001: Phong thay doi tu San the duc sang Phong STEM 101.',
   '2025-03-20 15:00:00', '2025-03-20 15:30:00'),
  (6,  'SKILL', 'Ky nang moi duoc gan cho ban',
   'TL Le Anh Khoa da gan ky nang Computer Vision & OpenCV cho ho so cua ban.',
   '2025-03-01 10:00:00', '2025-03-01 10:30:00'),
  (19, 'SKILL', 'Ky nang moi duoc gan cho ban',
   'TL Pham Thi Ngoc da gan ky nang Lap trinh Dobot/uArm cho ho so cua ban.',
   '2025-02-28 14:00:00', '2025-02-28 14:30:00'),
  (6,  'TEAM', 'Ban da duoc them vao Team Drone & UAV',
   'Manager da xac nhan ban (Vu Hoang Long) la thanh vien chinh thuc cua Team Drone & UAV.',
   '2025-01-15 09:00:00', '2025-01-15 09:30:00'),
  (10, 'TEAM', 'Ban da duoc them vao Team Arm Bot',
   'Manager da xac nhan ban (Trinh Van Nam) la thanh vien chinh thuc cua Team Arm Bot.',
   '2025-01-15 09:00:00', '2025-01-15 09:30:00'),
  -- Expense notifications: approved_by = Manager (Nguyen Van Minh)
  (6,  'TRANSACTION', 'Cac khoan chi buoi S1 da duoc manager duyet',
   'Manager Nguyen Van Minh da phe duyet 3 khoan chi Drone CB S1: van chuyen 150k, nuoc 80k, in tai lieu 120k.',
   '2025-03-04 09:15:00', '2025-03-04 09:45:00'),
  (10, 'TRANSACTION', 'Khoan chi cua ban da duoc manager duyet',
   'Manager Nguyen Van Minh da phe duyet Expense 200.000 VND - Van chuyen Dobot den THPT Tran Dai Nghia S1.',
   '2025-03-11 10:05:00', '2025-03-11 10:30:00'),
  (10, 'TRANSACTION', 'Khoan chi cua ban bi manager tu choi',
   'Manager tu choi Expense 350.000 VND - Mua day cap USB cho Dobot. Ly do: can kem hoa don hop le.',
   '2025-03-14 10:10:00', '2025-03-14 10:30:00'),
  (15, 'TRANSACTION', 'Yeu cau chi phi dang cho manager duyet',
   'Expense 500.000 VND - In tai lieu 35 bo khoa Drone CB dang cho Manager phe duyet.',
   '2025-03-02 11:00:00', '2025-03-02 11:10:00'),
  -- Contribution notifications
  (6,  'TRANSACTION', 'Dong gop quy thanh cong',
   'Ban da dong gop 200.000 VND vao Quy Dong Gop Member thang 3/2025. Cam on su dong gop cua ban.',
   '2025-03-01 08:05:00', '2025-03-01 08:30:00'),
  (10, 'TRANSACTION', 'Dong gop quy thanh cong',
   'Ban da dong gop 200.000 VND vao Quy Dong Gop Member thang 3/2025. Cam on su dong gop cua ban.',
   '2025-03-01 09:05:00', '2025-03-01 09:30:00');


-- =========================
-- AUDIT LOGS
-- user_id tham chieu user table (khong phai member_id):
--   Manager=user_id=1, EquipMgr1=2, EquipMgr2=3
--   PC1=user_id=4, PC2=user_id=5
--   TL Drone=user_id=6, TL ArmBot=user_id=7
-- =========================
INSERT INTO audit_logs (user_id, action, entity_type, entity_id, description) VALUES
  (1, 'APPROVE_REQUEST',    13, 1, 'Manager phe duyet REQ-2025-001 Drone CB - THPT Le Quy Don'),
  (1, 'APPROVE_REQUEST',    13, 2, 'Manager phe duyet REQ-2025-002 Drone Lap Trinh - THPT NTMK'),
  (1, 'APPROVE_REQUEST',    13, 3, 'Manager phe duyet REQ-2025-003 ArmBot CB - THPT Tran Dai Nghia'),
  (1, 'APPROVE_REQUEST',    13, 4, 'Manager phe duyet REQ-2025-004 ArmBot NC - THPT Gia Dinh'),
  (1, 'APPROVE_REQUEST',    13, 6, 'Manager phe duyet REQ-2025-006 Drone Racing Event'),
  (1, 'APPROVE_REQUEST',    13, 7, 'Manager phe duyet REQ-2025-007 Robot Arm Challenge Event'),
  (6, 'CREATE_ASSIGNMENT',   1, 1, 'TL Le Anh Khoa phan cong GV Vu Hoang Long day buoi 1 REQ-001'),
  (7, 'CREATE_ASSIGNMENT',   1, 24,'TL Pham Thi Ngoc phan cong GV Trinh Van Nam day buoi 1 REQ-003'),
  (6, 'APPROVE_ASSIGNMENT',  1, 1, 'TL Le Anh Khoa duyet phan cong buoi 1-6 REQ-001'),
  (7, 'APPROVE_ASSIGNMENT',  1, 24,'TL Pham Thi Ngoc duyet phan cong buoi 1-3 REQ-003'),
  (1, 'APPROVE_EXPENSE',    22, 1, 'Manager duyet 3 khoan chi buoi Drone CB S1 (van chuyen+nuoc+in)'),
  (1, 'APPROVE_EXPENSE',    22, 5, 'Manager duyet Expense van chuyen Dobot 200k ArmBot CB S1'),
  (1, 'REJECT_EXPENSE',     22, 8, 'Manager tu choi Expense 350k mua cap USB - thieu hoa don'),
  (4, 'CREATE_REQUEST',     13, 1, 'PC Nguyen Thi Hoa tao REQ-2025-001 Drone CB - THPT Le Quy Don'),
  (5, 'CREATE_REQUEST',     13, 3, 'PC Tran Minh Duc tao REQ-2025-003 ArmBot CB - THPT Tran Dai Nghia'),
  (2, 'LEND_EQUIPMENT',      8, 1, 'Equip Manager cho muon DJI Tello #3 cho GV Vu Hoang Long'),
  (2, 'RETURN_EQUIPMENT',    8, 1, 'Equip Manager ghi nhan tra DJI Tello #3, tinh trang tot'),
  (8, 'CREATE_CONTRIBUTION', 22, 8,'Vu Hoang Long dong gop 200.000 VND vao Quy Dong Gop thang 3/2025'),
  (9, 'CREATE_CONTRIBUTION', 22, 9,'Trinh Van Nam dong gop 200.000 VND vao Quy Dong Gop thang 3/2025');
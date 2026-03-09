flowchart TD
    %% =====================================================
    %%  Activity: Create Request → First approval (Manager)
    %%  Pattern giống các *.mmd template: chỉ Mermaid + comment %%
    %% =====================================================

    %% ==== Create Request (Program Coordinator + System) ====
    Start([Bắt đầu]) --> A[Program Coordinator: Nhập form tạo yêu cầu]
    A --> B{Chọn đúng 1 trong<br/>Môn học / Khóa học / Sự kiện?}
    B -->|Không| Err1[Trả lỗi: phải chọn đúng một / không chọn nhiều]
    B -->|Có| C{ProgramCoordinatorId<br/>hợp lệ và tồn tại?}
    C -->|Không| Err2[Trả lỗi: Program Coordinator không hợp lệ / không tồn tại]
    C -->|Có| D{Có ít nhất 1 phiên?}
    D -->|Không| Err3[Trả lỗi: Phải có ít nhất một phiên]
    D -->|Có| E{Entity đã chọn<br/>Subject/Course/Event tồn tại?}
    E -->|Không| Err4[Trả lỗi: Môn/Khóa/Sự kiện không tồn tại]
    E -->|Có| F{Số phiên = NumberOfSession<br/>của entity?}
    F -->|Không| Err5[Trả lỗi: Số lượng phiên không đúng]
    F -->|Có| G{Thời lượng từng phiên<br/>khớp cấu hình?}
    G -->|Không| Err6[Trả lỗi: Thời lượng phiên không đúng]
    G -->|Có| H{Attachments: FileName, FileUrl,<br/>uploader member hợp lệ?}
    H -->|Không| Err7[Trả lỗi: Attachment không hợp lệ]
    H -->|Có| I[Sinh RequestCode]
    I --> J{Mỗi phiên: EndAt > StartAt?}
    J -->|Không| Err8[Trả lỗi: Giờ kết thúc phải sau giờ bắt đầu]
    J -->|Có| K[Bắt đầu transaction]
    K --> L[Lưu Request + Sessions]
    L --> M[Lưu Attachments]
    M --> N[Commit transaction]
    N --> O[Request trạng thái Pending]

    %% ==== Assign teams for each session (Leader/Admin) ====
    O --> P[Leader/Admin: Gán đội cho từng phiên<br/>TeamSession per Session]
    P --> Q{Tất cả phiên đều<br/>đã có ít nhất 1 TeamSession?}
    Q -->|Chưa| P

    %% ==== First approval (Manager) ====
    Q -->|Có| R[Manager: Thực hiện Duyệt]
    R --> S{Request tồn tại?}
    S -->|Không| End1([Kết thúc: null])
    S -->|Có| T{Có phiên nào chưa<br/>có TeamSession?}
    T -->|Có| Err9[Trả lỗi: Phải gán đội cho tất cả các phiên]
    T -->|Không| U[Bắt đầu transaction]
    U --> V[Với mỗi Session chưa có Assignment:<br/>tạo Assignment theo TeachersRequired, TasRequired]
    V --> W[Request.Status = Approved<br/>ApprovedAt = now]
    W --> X[Tất cả Session.Status = Approved]
    X --> Y{approvedByMemberId<br/>truyền vào?}
    Y -->|Có| Z{Member đó tồn tại?}
    Z -->|Không| Err10[Trả lỗi: Member không tồn tại]
    Z -->|Có| AA[Gán ApprovedByMemberId, UpdatedAt]
    Y -->|Không| AA
    AA --> AB[Update Request, SaveChanges]
    AB --> AC[Commit transaction]
    AC --> AD([Kết thúc: Request đã duyệt lần 1])

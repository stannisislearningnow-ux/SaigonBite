# UC1 EP/BVA test plan — execution evidence must be filled in by the team

Use these as planned test cases, not as proof that a test has already run. Enter the actual result, Pass/Fail, tester ID, date and screenshot/evidence in the supplied Team Workbook only after running the case against your local build. Numeric values are VND and distances are kilometres.

| Test ID | FR / BR | Test technique | Input / action | Expected result |
|---|---|---|---|---|
| T-01 | FR3 / BR1 | BVA below | Item subtotal = 49,999 | Reject; no order or payment row is saved |
| T-02 | FR3 / BR1 | BVA at | Item subtotal = 50,000 | Minimum-order validation passes |
| T-03 | FR3 / BR2 | BVA at | Distance = 8.00 km | Coverage validation passes |
| T-04 | FR3 / BR2 | BVA above | Distance = 8.01 km | Reject; no order is saved |
| T-05 | FR7 / BR3 | BVA at | Distance = 2.00 km | Delivery fee = 15,000 |
| T-06 | FR7 / BR3 | BVA above | Distance = 2.01 km | Delivery fee = 20,000 |
| T-07 | FR7 / BR3 | BVA at | Distance = 5.00 km | Delivery fee = 30,000 |
| T-08 | FR7 / BR3 | BVA above | Distance = 5.01 km | Delivery fee = 37,000 |
| T-09 | FR7 / BR3 | BVA at | Distance = 8.00 km | Delivery fee = 51,000 |
| T-10 | FR7 / BR4 | BVA at start | Placement at 11:00 | Rush surcharge = 20% of D |
| T-11 | FR7 / BR4 | BVA at end | Placement at 13:00 | No rush surcharge |
| T-12 | FR7 / BR4 | BVA at start | Placement at 17:30 | Rush surcharge = 20% of D |
| T-13 | FR7 / BR4 | BVA at end | Placement at 19:30 | No rush surcharge |
| T-14 | FR7 / BR5 | EP | Rain snapshot = false | Rain surcharge = 0 |
| T-15 | FR7 / BR5 | EP | Rain snapshot = true | Rain surcharge = 10,000 |
| T-16 | FR7 / BR6 | BVA below | Subtotal = 299,999 | Delivery fee and rush surcharge are not waived |
| T-17 | FR7 / BR6 | BVA at | Subtotal = 300,000; rain = true | Delivery fee = 0, rush = 0, rain = 10,000 |
| T-18 | FR5 / BR7 | BVA below | Load snapshot = 29.99% | Quiet Kitchen discount = 10% of S |
| T-19 | FR5 / BR7 | BVA at | Load snapshot = 30.00% | Quiet Kitchen discount = 0 |
| T-20 | FR4 / BR8 | BVA below | Load snapshot = 89.99% | Hub can accept the order if other rules pass |
| T-21 | FR4 / BR8 | BVA at | Load snapshot = 90.00% | Reject and ask customer to choose another hub |
| T-22 | FR6 / BR9 | EP | 10% voucher, cap 30,000; eligible subtotal | Discount is 10% of (S-Q), limited to 30,000 |
| T-23 | FR6 / BR9 | EP | Fixed voucher greater than S-Q | Discount is limited to S-Q |
| T-24 | FR6 / BR9 | BVA | S is one dong below voucher minimum | Voucher is rejected; minimum is checked against S |
| T-25 | FR6 / BR9 | EP | Voucher inactive or outside validity dates | Reject voucher; do not apply discount |
| T-26 | FR7 / BR11 | BVA below half | Raw total = 64,499 | Rounded total = 64,000 |
| T-27 | FR7 / BR11 | BVA at half | Raw total = 64,500 | Rounded total = 65,000 |
| T-28 | FR2 / BR12 | BVA below | Quantity = 0 | Reject the line |
| T-29 | FR2 / BR12 | BVA at | Quantity = 1 and 20 | Both boundary quantities accepted |
| T-30 | FR2 / BR12 | BVA above | Quantity = 21 | Reject the line |
| T-31 | FR2 / BR12 | BVA at | 1 line and 30 lines | Both boundary line counts accepted if all lines otherwise valid |
| T-32 | FR2 / BR12 | BVA above | 31 lines | Reject the order |
| T-33 | FR9 / BR13 | EP | Local Customer selects Apple Pay | Reject incompatible method |
| T-34 | FR9 / BR13 | EP | Foreign Tourist selects MoMo | Reject incompatible method |
| T-35 | FR10 / BR14 | BVA at | Rounded total = 1,000,000; COD | COD allowed |
| T-36 | FR10 / BR14 | BVA above | Rounded total = 1,001,000; COD | COD not offered / rejected |
| T-37 | FR8 / BR17 | EP | Edit while status = Placed | Edit allowed and original snapshots reused |
| T-38 | FR8 / BR17 | EP | Edit while status = Preparing | Reject edit |
| T-39 | FR12 / BR16 | EP | Customer cancels Confirmed online-paid order | Cancelled and simulated full refund recorded |
| T-40 | FR12 / BR16 | EP | Customer cancels Preparing order | Reject cancellation |

## State-machine checks

Run all eight allowed transitions from the project specification and record their evidence in the `State Tests` sheet:

1. Placed → Confirmed — Kitchen Staff belonging to the order's hub.
2. Placed → Cancelled — Customer; or Kitchen Staff with a rejection reason.
3. Confirmed → Preparing — Kitchen Staff belonging to the order's hub.
4. Confirmed → Cancelled — Customer or System Admin.
5. Preparing → Ready — Kitchen Staff belonging to the order's hub.
6. Ready → Out for Delivery — assigned Shipper only.
7. Out for Delivery → Delivered — assigned Shipper; COD cash must be confirmed.
8. Out for Delivery → Failed — assigned Shipper with a customer-unreachable reason.

At least five invalid transitions must also be attempted through the service/controller endpoint, not only by hiding buttons:

| Invalid test | From | Attempted to | Actor | Expected |
|---|---|---|---|---|
| S-01 | Delivered | Preparing | Kitchen Staff | Reject terminal-state transition |
| S-02 | Cancelled | Confirmed | System Admin | Reject terminal-state transition |
| S-03 | Preparing | Cancelled | Customer | Reject; customer cancellation is not allowed after Preparing |
| S-04 | Ready | Delivered | Shipper | Reject; must go through Out for Delivery |
| S-05 | Placed | Ready | Kitchen Staff | Reject; must Confirm, then Prepare, then Ready |
| S-06 | Ready | Out for Delivery | unassigned Shipper | Reject until admin assigns that shipper |
| S-07 | Out for Delivery | Delivered | assigned Shipper, COD not confirmed | Reject under BR14 |

The workbook currently has blank test result fields. Do not mark these tests as passed until you have run them and captured genuine evidence.


## Added UC1 basket and online payment tests

| Test ID | FR / BR | Action | Expected result |
|---|---|---|---|
| T-41 | FR2 / BR12 | Set one basket line quantity to 1, then 20 | Both quantities are saved; line total and basket subtotal update |
| T-42 | FR2 / BR12 | Set quantity to 0 or 21 | Update is rejected; saved quantity is unchanged |
| T-43 | FR2 / BR12 | Remove one item from a multi-item basket | Only the selected line is removed; other lines remain |
| T-44 | FR9 / BR13 | In Development, force an online mock payment decline | UI shows `DECLINED`; no order or payment record is saved; basket remains |
| T-45 | FR9 / BR13 | Untick failure simulation and retry the same checkout | Mock authorization succeeds; one `Placed` order and payment record are created |
| T-46 | FR9 / BR13 | Attempt to force-decline Cash on Delivery | The simulation rejects this combination; COD remains a cash-on-delivery flow |

## Automated workflow integration tests included in the project

The xUnit project includes SQLite in-memory integration tests for the service layer. They create a temporary relational database per test and cover: Kitchen Staff confirming an order for their own hub; rejection of an invalid actor transition; kitchen rejection requiring a reason; full simulated refund after a customer's online-paid cancellation; customer cancellation blocked after `Preparing`; COD delivery blocked until cash is confirmed; dispatch blocked until a shipper is assigned; admin shipper assignment followed by dispatch; and Failed delivery requiring a reason. A further order-service integration test verifies that a declined online payment creates no order/payment and that a retry without the decline switch creates a `Placed` order.

These are executable test cases, not pre-filled results. Run them in Visual Studio Test Explorer and record the actual outcome in the workbook only after they pass locally.

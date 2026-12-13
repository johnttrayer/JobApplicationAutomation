// JavaScript source code
let capturedJob = null;

document.getElementById("captureButton")
    .addEventListener("click", captureJobPosting);

document.getElementById("sendJobButton")
    .addEventListener("click", sendJobToApplication);

document.getElementById("saveTokenButton")
    .addEventListener("click", saveApiToken);

document.getElementById("testConnectionButton")
    .addEventListener("click", testApiConnection);

initializeConnectionSettings();

// ============================================================
// CAPTURE JOB POSTING
// ============================================================

async function captureJobPosting() {

    const status = document.getElementById("status");
    const results = document.getElementById("results");

    status.style.color = "inherit";

    status.textContent = "Reading job posting...";
    results.replaceChildren();

    capturedJob = null;

    document.getElementById("sendJobButton").disabled = true;

    try {

        // ----------------------------------------------------
        // Get the active browser tab.
        // ----------------------------------------------------

        const [tab] = await chrome.tabs.query({
            active: true,
            currentWindow: true
        });

        if (!tab || !tab.url || !tab.id) {
            throw new Error("No active browser tab was found.");
        }

        const currentUrl = new URL(tab.url);

        if (
            currentUrl.hostname !== "indeed.com" &&
            !currentUrl.hostname.endsWith(".indeed.com")
        ) {
            throw new Error(
                "Please open an Indeed job posting first."
            );
        }


        // ----------------------------------------------------
        // Extract information from the Indeed page.
        // ----------------------------------------------------

        const injection = await chrome.scripting.executeScript({

            target: {
                tabId: tab.id
            },

            func: () => {

                // ====================================================
                // 1. JOB TITLE
                // ====================================================

                const jobTitle =
                    document.querySelector(
                        '[data-testid="vj-job-title"]'
                    )?.innerText.trim()

                    || document.querySelector("h1")
                        ?.innerText.trim()

                    || document.querySelector(
                        'meta[property="og:title"]'
                    )?.content?.split(" - Indeed.com")[0]?.trim()

                    || "";


                // ====================================================
                // 2. COMPANY, LOCATION AND WORK ARRANGEMENT
                // ====================================================

                let companyName = "";
                let location = "";
                let workArrangement = "";

                const companyMetadata = document.querySelector(
                    '[data-testid="company-info-metadata"]'
                );

                if (companyMetadata) {

                    // The metadata container has one direct child DIV.
                    const metadataContent =
                        companyMetadata.querySelector(
                            ":scope > div"
                        );

                    if (metadataContent) {

                        // Direct child DIVs:
                        // 0 = Company hyperlink
                        // 1 = Location
                        // 2 = Work arrangement (optional)

                        const metadataDivs = Array.from(
                            metadataContent.children
                        ).filter(element =>
                            element.tagName === "DIV"
                        );

                        // Company name.
                        const companyLink =
                            metadataDivs[0]?.querySelector("a");

                        if (companyLink) {
                            companyName =
                                companyLink.innerText.trim();
                        }

                        // Location.
                        if (metadataDivs.length >= 2) {
                            location =
                                metadataDivs[1].innerText.trim();
                        }

                        // Remote, Hybrid, or other work arrangement.
                        if (metadataDivs.length >= 3) {
                            workArrangement =
                                metadataDivs[2].innerText.trim();
                        }
                    }
                }


                // ====================================================
                // 3. SALARY RANGE AND EMPLOYMENT TYPE
                // ====================================================

                let salaryRange = "";
                let employmentType = "";

                if (companyMetadata) {

                    // Compensation is the next sibling of company metadata.
                    const compensationContainer =
                        companyMetadata.nextElementSibling;

                    if (compensationContainer) {

                        // The compensation container has one direct child
                        // DIV, whose children contain salary, separator,
                        // and employment type.

                        const compensationContent =
                            compensationContainer.querySelector(
                                ":scope > div"
                            );

                        if (compensationContent) {

                            const compensationDivs = Array.from(
                                compensationContent.children
                            ).filter(element =>
                                element.tagName === "DIV"
                            );

                            // First child = Salary range.
                            if (compensationDivs.length >= 1) {
                                salaryRange =
                                    compensationDivs[0].innerText.trim();
                            }

                            // Third child = Employment type.
                            // Second child is the decorative separator.
                            if (compensationDivs.length >= 3) {
                                employmentType =
                                    compensationDivs[2].innerText.trim();
                            }
                        }
                    }
                }


                // ====================================================
                // 4. FULL JOB DESCRIPTION
                // ====================================================

                const descriptionElement =
                    document.querySelector(
                        ".simple-job-description-html"
                    );

                const jobDescription = descriptionElement
                    ? descriptionElement.innerText.trim()
                    : "";


                // ====================================================
                // 5. APPLY URL
                // ====================================================

                const applyLink = document.querySelector(
                    '[data-testid="primary-apply-action"] a'
                );

                const applyUrl = applyLink
                    ? new URL(
                        applyLink.getAttribute("href"),
                        window.location.href
                    ).href
                    : "";


                // ====================================================
                // 6. RETURN CAPTURED JOB INFORMATION
                // ====================================================

                return {

                    jobTitle,

                    companyName,

                    location,

                    workArrangement,

                    salaryRange,

                    employmentType,

                    jobDescription,

                    postingUrl: window.location.href,

                    applyUrl,

                    capturedAt: new Date().toISOString()
                };
            }
        });


        // ----------------------------------------------------
        // Validate the returned capture.
        // ----------------------------------------------------

        const job = injection[0]?.result;

        if (!job) {
            throw new Error(
                "The browser did not return any captured job information."
            );
        }

        if (!job.jobTitle) {
            throw new Error(
                "Could not identify the job title. " +
                "The page may not have finished loading."
            );
        }

        if (!job.jobDescription) {
            throw new Error(
                "Could not identify the job description. " +
                "Manual review is required."
            );
        }


        // ----------------------------------------------------
        // Display captured information.
        // ----------------------------------------------------

        capturedJob = job;

        displayResults(job);

        document.getElementById("sendJobButton").disabled = false;

        status.textContent =
            "Job posting captured successfully.";

        status.style.color = "green";

    } catch (error) {

        status.textContent = error.message;
        status.style.color = "red";

        console.error(
            "Job posting capture error:",
            error
        );
    }
}


// ============================================================
// DISPLAY CAPTURED INFORMATION
// ============================================================

function displayResults(job) {

    const results = document.getElementById("results");

    results.replaceChildren();


    // --------------------------------------------------------
    // Reusable field display function.
    // --------------------------------------------------------

    function addField(label, value) {

        const container = document.createElement("div");

        container.className = "field";

        const heading = document.createElement("strong");

        heading.textContent = label;

        const content = document.createElement("div");

        content.textContent =
            value || "Not identified";

        container.append(
            heading,
            content
        );

        results.appendChild(container);
    }


    // ========================================================
    // JOB INFORMATION
    // ========================================================

    addField("Job Title", job.jobTitle);

    addField("Company Name", job.companyName);

    addField("Location", job.location);

    addField("Work Arrangement", job.workArrangement);

    addField("Salary Range", job.salaryRange);

    addField("Employment Type", job.employmentType);


    // ========================================================
    // POSTING AND APPLICATION URLS
    // ========================================================

    addField("Original Posting URL", job.postingUrl);

    addField("Apply URL", job.applyUrl);


    // ========================================================
    // CAPTURE DATE
    // ========================================================

    addField(
        "Captured At",
        job.capturedAt
            ? new Date(job.capturedAt).toLocaleString()
            : ""
    );


    // ========================================================
    // FULL JOB DESCRIPTION
    // ========================================================

    const descriptionHeading =
        document.createElement("strong");

    descriptionHeading.textContent =
        "Full Job Description";


    const description =
        document.createElement("div");

    description.className = "description";

    description.textContent =
        job.jobDescription || "Not identified";


    results.append(
        descriptionHeading,
        description
    );
}


const API_BASE_URL = "https://localhost:7082";

async function initializeConnectionSettings() {

    const connectionStatus =
        document.getElementById("connectionStatus");

    try {
        const stored = await chrome.storage.local.get(
            "browserCaptureToken"
        );

        if (stored.browserCaptureToken) {
            connectionStatus.textContent =
                "API token is saved.";
            connectionStatus.style.color = "green";
        }

    } catch (error) {
        connectionStatus.textContent =
            "Unable to load saved connection settings.";
        connectionStatus.style.color = "red";
    }
}

async function saveApiToken() {

    const tokenInput =
        document.getElementById("apiToken");

    const connectionStatus =
        document.getElementById("connectionStatus");

    const token = tokenInput.value.trim();

    if (!token) {
        connectionStatus.textContent =
            "Please enter your API token.";

        connectionStatus.style.color = "red";
        return;
    }

    try {
        await chrome.storage.local.set({
            browserCaptureToken: token
        });

        tokenInput.value = "";

        connectionStatus.textContent =
            "API token saved successfully.";

        connectionStatus.style.color = "green";

    } catch (error) {
        connectionStatus.textContent =
            "Unable to save API token.";

        connectionStatus.style.color = "red";
    }
}

async function testApiConnection() {

    const connectionStatus =
        document.getElementById("connectionStatus");

    connectionStatus.textContent =
        "Testing application connection...";

    connectionStatus.style.color = "#333";

    try {
        const stored = await chrome.storage.local.get(
            "browserCaptureToken"
        );

        const token = stored.browserCaptureToken;

        if (!token) {
            throw new Error(
                "Save your API token before testing the connection."
            );
        }

        const response = await fetch(
            `${API_BASE_URL}/ExtractedJobOpportunities/TestBrowserCaptureConnection`,
            {
                method: "GET",
                headers: {
                    "X-Browser-Capture-Token": token
                },
                credentials: "omit",
                cache: "no-store"
            }
        );

        if (response.status === 401) {
            throw new Error(
                "Authentication failed. Check your API token."
            );
        }

        if (!response.ok) {
            throw new Error(
                `Application returned HTTP ${response.status}.`
            );
        }

        const result = await response.json();

        connectionStatus.textContent =
            result.message || "Connection successful.";

        connectionStatus.style.color = "green";

    } catch (error) {

        connectionStatus.textContent =
            error.message.includes("Failed to fetch")
                ? "Connection failed. Check that the Web application is running and its HTTPS development certificate is trusted."
                : error.message;

        connectionStatus.style.color = "red";
    }
}

async function sendJobToApplication() {

    const status = document.getElementById("status");
    const sendButton = document.getElementById("sendJobButton");

    if (!capturedJob) {
        status.textContent = "Capture a job posting first.";
        status.style.color = "red";
        return;
    }

    sendButton.disabled = true;

    status.textContent = "Sending job to application...";
    status.style.color = "#333";

    try {

        // Retrieve the previously saved API token.
        const stored = await chrome.storage.local.get(
            "browserCaptureToken"
        );

        const token = stored.browserCaptureToken;

        if (!token) {
            throw new Error(
                "API token not found. Save your connection settings first."
            );
        }

        // Build the request expected by BrowserJobCaptureRequest.
        const payload = {
            jobTitle: capturedJob.jobTitle,
            companyName: capturedJob.companyName,
            location: capturedJob.location,
            workArrangement: capturedJob.workArrangement,
            salaryRange: capturedJob.salaryRange,
            employmentType: capturedJob.employmentType,
            jobDescription: capturedJob.jobDescription,
            postingUrl: capturedJob.postingUrl,
            applyUrl: capturedJob.applyUrl,
            capturedAt: capturedJob.capturedAt
        };

        // Submit the captured job using authenticated POST.
        const response = await fetch(
            `${API_BASE_URL}/ExtractedJobOpportunities/CaptureFromBrowser`,
            {
                method: "POST",
                headers: {
                    "Content-Type": "application/json",
                    "X-Browser-Capture-Token": token
                },
                credentials: "omit",
                cache: "no-store",
                body: JSON.stringify(payload)
            }
        );

        const result = await response.json().catch(() => null);

        if (response.status === 401) {
            throw new Error(
                "Authentication failed. Check your saved API token."
            );
        }

        if (response.status === 404) {
            throw new Error(
                "No matching extracted job opportunity was found. " +
                "The posting must already exist in the application."
            );
        }

        if (response.status === 409) {
            throw new Error(
                "Multiple matching job opportunities were found. " +
                "Please review the records in the application."
            );
        }

        if (!response.ok) {
            throw new Error(
                result?.message ||
                `Application returned HTTP ${response.status}.`
            );
        }

        status.textContent =
            result?.message ||
            "Job successfully sent to JobApplicationAutomation.";

        status.style.color = "green";

        // Prevent accidentally submitting the same capture twice.
        sendButton.disabled = true;

    } catch (error) {

        status.textContent =
            error.message.includes("Failed to fetch")
                ? "Unable to reach the application. Verify that the Web application is running."
                : error.message;

        status.style.color = "red";

        // Permit another attempt after a failed submission.
        sendButton.disabled = false;
    }
}
